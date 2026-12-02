// Inicio de sesión. Después de entrar, cada perfil va a su página:
// Reportante → Reportar avería · Mantenimiento → Bandeja de mantenimiento.
(() => {
  const PAGINA_DE = { Reportante: 'index.html', Mantenimiento: 'bandeja.html' };
  const formulario = document.getElementById('formulario-acceso');
  const correo = document.getElementById('correo');
  const clave = document.getElementById('clave');
  const boton = document.getElementById('boton-entrar');
  const mensaje = document.getElementById('mensaje');

  function mostrarError(texto) {
    mensaje.textContent = texto;
    mensaje.hidden = false;
  }

  // Si ya hay sesión, no hace falta volver a entrar.
  Api.pedir('/api/sesion').then((r) => {
    if (r.ok) location.replace(PAGINA_DE[r.datos.perfil]);
  }).catch(() => {});

  formulario.addEventListener('submit', async (evento) => {
    evento.preventDefault();
    mensaje.hidden = true;
    if (!correo.value.trim() || !clave.value) {
      mostrarError('Escribe tu correo y tu contraseña.');
      return;
    }
    boton.disabled = true;
    try {
      const r = await Api.enviar('/api/sesion', 'POST', { correo: correo.value.trim(), clave: clave.value });
      if (r.ok) {
        location.replace(PAGINA_DE[r.datos.perfil]);
        return;
      }
      mostrarError(r.datos?.errores?.join(' ') || `No se pudo iniciar sesión (error ${r.estado}).`);
      clave.value = '';
      clave.focus();
    } catch (error) {
      mostrarError(error.message);
    } finally {
      boton.disabled = false;
    }
  });
})();
