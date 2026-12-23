(() => {
    const form = document.getElementById('editor');
    const foto = document.getElementById('foto');
    const botonesGuardar = [...form.querySelectorAll('.acciones button')];
    let guardando = false;

    foto.addEventListener('error', () => avisar('No se puede leer esta imagen. El archivo puede estar dañado.'));

    const proporcion = () => parseFloat(form.elements.proporcion.value) || NaN;

    const cropper = new Cropper(foto, {
        viewMode: 1,
        aspectRatio: proporcion(),
        autoCropArea: 1,
        preview: '#previa',
        // El navegador ya aplica la orientación EXIF, igual que el servidor.
        checkOrientation: false,
        dragMode: 'move',
        ready() { botonesGuardar.forEach(b => b.disabled = !window.puedeGuardar); },
    });

    form.querySelectorAll('[name=proporcion]').forEach(r =>
        r.addEventListener('change', () => cropper.setAspectRatio(proporcion())));

    // Al girar, la imagen puede no entrar en el área visible: se vuelve a encuadrar.
    form.querySelectorAll('[data-rotar]').forEach(b => b.addEventListener('click', () => {
        cropper.clear();
        cropper.rotate(Number(b.dataset.rotar));
        const c = cropper.getContainerData();
        const i = cropper.getCanvasData();
        const escala = Math.min(c.width / i.width, c.height / i.height);
        const width = i.width * escala, height = i.height * escala;
        cropper.setCanvasData({ width, height, left: (c.width - width) / 2, top: (c.height - height) / 2 });
        cropper.crop();
    }));

    document.getElementById('reiniciar').addEventListener('click', () => cropper.reset());

    form.addEventListener('submit', async e => {
        e.preventDefault();
        if (guardando) return;
        guardando = true;
        botonesGuardar.forEach(b => b.disabled = true);
        avisar('');
        cargando(true);

        const d = cropper.getData(true);
        const datos = new FormData(form);
        datos.set('X', d.x);
        datos.set('Y', d.y);
        datos.set('Ancho', d.width);
        datos.set('Alto', d.height);
        datos.set('Rotacion', d.rotate || 0);

        try {
            const r = await fetch(form.action, { method: 'POST', body: datos });
            const cuerpo = await r.json().catch(() => ({}));
            if (!r.ok) throw new Error(cuerpo.mensaje || 'No se pudo guardar. Recarga la página e intenta de nuevo.');

            sessionStorage.setItem('mensaje', cuerpo.mensaje);
            // La foto ya no está entre las pendientes: replace evita volver a ella con "Atrás".
            const seguir = e.submitter?.value === 'siguiente' && form.dataset.siguiente;
            location.replace(seguir || form.dataset.listado);
        } catch (err) {
            avisar(err instanceof TypeError ? 'No hay conexión con el servidor.' : err.message);
            cargando(false);
            guardando = false;
            botonesGuardar.forEach(b => b.disabled = false);
        }
    });
})();
