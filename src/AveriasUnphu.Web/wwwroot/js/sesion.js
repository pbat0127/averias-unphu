// Sesión del usuario en las páginas internas.
// Cada página indica qué perfil puede usarla. Sin sesión, se va al inicio de sesión;
// con otro perfil, se va a la página de ese perfil. La API también lo comprueba (401 / 403).
const Sesion = (() => {
  const PAGINA_DE = { Reportante: 'index.html', Mantenimiento: 'bandeja.html' };
  const nunca = () => new Promise(() => {});

  function pintarEncabezado(usuario) {
    const zona = document.getElementById('sesion');
    zona.innerHTML = '';
    const nombre = document.createElement('div');
    nombre.className = 'sesion__usuario';
    const fuerte = document.createElement('strong');
    fuerte.textContent = usuario.nombre;
    const perfil = document.createElement('span');
    perfil.textContent = `Perfil ${usuario.perfil}`;
    nombre.append(fuerte, perfil);
    const salir = document.createElement('button');
    salir.type = 'button';
    salir.className = 'boton-salir';
    salir.innerHTML = '<svg class="icono" viewBox="0 0 24 24" aria-hidden="true"><path d="M17 7l-1.41 1.41L18.17 11H8v2h10.17l-2.58 2.58L17 17l5-5zM4 5h8V3H4c-1.1 0-2 .9-2 2v14c0 1.1.9 2 2 2h8v-2H4V5z"/></svg>';
    const textoSalir = document.createElement('span');
    textoSalir.className = 'boton-salir__texto';
    textoSalir.textContent = 'Cerrar sesión';
    salir.append(textoSalir);
    salir.addEventListener('click', async () => {
      await Api.pedir('/api/sesion/salir', { method: 'POST' }).catch(() => {});
      location.replace('login.html');
    });
    zona.append(nombre, salir);
  }

  async function exigir(perfil) {
    const r = await Api.pedir('/api/sesion');
    if (r.estado === 401) { location.replace('login.html'); return nunca(); }
    if (!r.ok) throw new Error(`No se pudo comprobar la sesión (error ${r.estado}).`);
    if (r.datos.perfil !== perfil) { location.replace(PAGINA_DE[r.datos.perfil] || 'login.html'); return nunca(); }
    pintarEncabezado(r.datos);
    document.body.classList.remove('cargando');
    return r.datos;
  }

  return { exigir };
})();
