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
        ready() {
            botonesGuardar.forEach(b => b.disabled = !window.puedeGuardar);
            document.getElementById('mejoraAuto').disabled = false;
            aplicarMejora();
        },
        cropend: () => aplicarMejora(),
        zoom: () => requestAnimationFrame(aplicarMejora),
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

    document.getElementById('reiniciar').addEventListener('click', () => {
        cropper.reset();
        ponerMejora({});
    });

    // Mejoras de imagen. La vista previa usa filtros SVG con las mismas cuentas que Imagenes.Mejorar en el servidor.
    const campos = ['Luz', 'Contraste', 'Color', 'Nitidez'].map(n => form.elements[n]);

    function aplicarMejora() {
        const [luz, contraste, color, nitidez] = campos.map(c => Number(c.value));
        campos.forEach(c => c.nextElementSibling.value = c.value);
        form.classList.toggle('con-mejora', campos.some(c => Number(c.value) !== 0));

        const tabla = Array.from({ length: 256 }, (_, i) => {
            const v = Math.pow(i / 255, Math.pow(2, -luz / 100));
            return Math.min(1, Math.max(0, (v - .5) * (1 + contraste / 200) + .5)).toFixed(4);
        }).join(' ');
        const fuerza = nitidez * 1.5 / 100;
        const filtro = (id, lado) => `
            <filter id="${id}" x="0" y="0" width="1" height="1" color-interpolation-filters="sRGB">
                <feComponentTransfer>${['R', 'G', 'B'].map(c => `<feFunc${c} type="table" tableValues="${tabla}"/>`).join('')}</feComponentTransfer>
                <feColorMatrix type="saturate" values="${1 + color / 100}" result="ajustada"/>
                ${nitidez > 0 ? `<feGaussianBlur stdDeviation="${.002 * lado}" result="desenfocada"/>
                <feComposite in="ajustada" in2="desenfocada" operator="arithmetic" k1="0" k2="${1 + fuerza}" k3="${-fuerza}" k4="0"/>` : ''}
            </filter>`;
        const marco = cropper.getCropBoxData();
        const previa = document.getElementById('previa');
        document.getElementById('filtros').innerHTML =
            filtro('mejoraLienzo', Math.max(marco.width || 0, marco.height || 0)) + filtro('mejoraPrevia', previa.clientHeight);
    }

    function ponerMejora(valores) {
        campos.forEach(c => c.value = valores[c.name] ?? 0);
        aplicarMejora();
    }

    campos.forEach(c => c.addEventListener('input', aplicarMejora));
    document.getElementById('quitarMejoras').addEventListener('click', () => ponerMejora({}));

    // Propone valores según las zonas más claras y más oscuras del recorte. No usa el tono medio
    // para no aclarar de más a quien tiene la piel o la ropa oscura.
    document.getElementById('mejoraAuto').addEventListener('click', () => {
        const muestra = cropper.getCroppedCanvas({ maxWidth: 300, maxHeight: 300, fillColor: '#fff' });
        const px = muestra.getContext('2d').getImageData(0, 0, muestra.width, muestra.height).data;
        const luces = new Float32Array(px.length / 4);
        for (let i = 0; i < luces.length; i++)
            luces[i] = (.213 * px[i * 4] + .715 * px[i * 4 + 1] + .072 * px[i * 4 + 2]) / 255;
        luces.sort();
        const oscuro = luces[Math.floor(luces.length * .05)], claro = luces[Math.floor(luces.length * .95)];

        const a5 = v => Math.round(v / 5) * 5;
        const Luz = a5(Math.min(60, Math.max(0, (.92 - claro) * 160)));
        const gamma = Math.pow(2, -Luz / 100);
        const rango = Math.max(.01, Math.pow(claro, gamma) - Math.pow(oscuro, gamma));
        const Contraste = a5(Math.min(50, Math.max(0, (.85 / rango - 1) * 200)));
        ponerMejora({ Luz, Contraste, Nitidez: 20 });
    });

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
