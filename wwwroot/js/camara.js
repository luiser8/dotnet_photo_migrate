(() => {
    const $ = id => document.getElementById(id);
    const form = $('camara'), video = $('video'), lienzo = $('captura'), lista = $('dispositivo');
    const tomar = $('tomar'), repetir = $('repetir'), usar = $('usar');
    let flujo = null;

    // Pregunta con la ventana de confirmación; devuelve true si se acepta.
    const confirmar = texto => new Promise(resolver => {
        const ventana = $('reemplazar');
        const modal = bootstrap.Modal.getOrCreateInstance(ventana);
        let acepta = false;
        $('reemplazarTexto').textContent = texto;
        $('confirmarReemplazo').onclick = () => { acepta = true; modal.hide(); };
        ventana.addEventListener('hidden.bs.modal', () => resolver(acepta), { once: true });
        modal.show();
    });

    const motivos = {
        NotAllowedError: 'El navegador no tiene permiso para usar la cámara. Habilítalo en el candado de la barra de direcciones y recarga la página.',
        NotFoundError: 'No se encontró ninguna cámara. Conéctala y recarga la página.',
        NotReadableError: 'Otro programa está usando la cámara. Ciérralo y recarga la página.',
    };

    const detener = () => flujo?.getTracks().forEach(t => t.stop());

    async function iniciar(id) {
        detener();
        tomar.disabled = true;
        try {
            flujo = await navigator.mediaDevices.getUserMedia({
                audio: false,
                video: { width: { ideal: 1920 }, height: { ideal: 1080 }, ...(id && { deviceId: { exact: id } }) },
            });
            video.srcObject = flujo;
            await video.play();

            // Los nombres de las cámaras solo están disponibles después de dar permiso.
            const camaras = (await navigator.mediaDevices.enumerateDevices()).filter(d => d.kind === 'videoinput');
            const actual = flujo.getVideoTracks()[0].getSettings().deviceId;
            lista.replaceChildren(...camaras.map((c, i) =>
                new Option(c.label || `Cámara ${i + 1}`, c.deviceId, false, c.deviceId === actual)));
            lista.disabled = false;
            tomar.disabled = false;
            avisar('');
        } catch (e) {
            avisar(motivos[e.name] || 'No se pudo iniciar la cámara.');
        }
    }

    const mostrarCaptura = si => {
        lienzo.hidden = repetir.hidden = usar.hidden = !si;
        video.hidden = tomar.hidden = si;
        lista.disabled = si;
    };

    tomar.addEventListener('click', () => {
        lienzo.width = video.videoWidth;
        lienzo.height = video.videoHeight;
        lienzo.getContext('2d').drawImage(video, 0, 0);
        mostrarCaptura(true);
    });
    repetir.addEventListener('click', () => { mostrarCaptura(false); avisar(''); });
    lista.addEventListener('change', () => iniciar(lista.value));

    form.addEventListener('submit', async e => {
        e.preventDefault();
        if (usar.hidden || usar.disabled) return;
        usar.disabled = repetir.disabled = true;
        avisar('');
        cargando(true);
        try {
            const datos = new FormData(form);
            datos.set('imagen', await new Promise(r => lienzo.toBlob(r, 'image/jpeg', 0.95)), 'captura.jpg');

            const enviar = () => fetch(form.action, { method: 'POST', body: datos });
            let r = await enviar();
            let cuerpo = await r.json().catch(() => ({}));
            if (r.status === 409) {
                cargando(false);
                if (!await confirmar(`${cuerpo.mensaje} ¿Reemplazarla por esta captura?`)) return;
                cargando(true);
                datos.set('reemplazar', 'true');
                r = await enviar();
                cuerpo = await r.json().catch(() => ({}));
            }
            if (!r.ok) throw new Error(cuerpo.mensaje || 'No se pudo guardar la captura.');
            detener();
            location.href = cuerpo.url;
        } catch (err) {
            avisar(err instanceof TypeError ? 'No hay conexión con el servidor.' : err.message);
        } finally {
            cargando(false);
            usar.disabled = repetir.disabled = false;
        }
    });

    if (navigator.mediaDevices?.getUserMedia) iniciar();
    else avisar('La cámara solo funciona si la aplicación se abre por HTTPS o en este mismo equipo (localhost).');
})();
