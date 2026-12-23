// Avisos flotantes e indicador de carga, comunes a todas las pantallas.
(() => {
    const fondo = document.getElementById('loading-backdrop');
    window.cargando = si => fondo.classList.toggle('d-none', !si);

    // tipo: 'success' se oculta solo; 'danger' queda hasta que el usuario lo cierre. Sin texto: limpia los avisos.
    window.avisar = (texto, tipo = 'danger') => {
        const contenedor = document.getElementById('avisos');
        if (!texto) return contenedor.replaceChildren();
        // Un error reemplaza al anterior, pero no tapa el resultado de un guardado.
        contenedor.querySelectorAll('.toast-danger').forEach(t => t.remove());

        const aviso = document.getElementById('plantilla-aviso').content.firstElementChild.cloneNode(true);
        aviso.classList.add(`toast-${tipo}`);
        aviso.querySelector('i').classList.add(tipo === 'success' ? 'fa-check-circle' : 'fa-times-circle');
        aviso.querySelector('.texto').textContent = texto;
        contenedor.append(aviso);
        new bootstrap.Toast(aviso, { autohide: tipo === 'success', delay: 5000 }).show();
    };

    // Resultado del guardado hecho en la página anterior.
    const mensaje = sessionStorage.getItem('mensaje');
    if (mensaje) {
        sessionStorage.removeItem('mensaje');
        avisar(mensaje, 'success');
    }

    document.addEventListener('submit', e => { if (!e.defaultPrevented) cargando(true); });
    window.addEventListener('pageshow', () => cargando(false));
})();
