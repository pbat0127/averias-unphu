// Bandeja de seguimiento del perfil Mantenimiento (tarea 3.3). Solo la ve el perfil Mantenimiento.
// Lista las solicitudes por prioridad, filtra por estado, aula y equipo, y avanza el estado:
// Pendiente → En proceso → Resuelta.
(() => {
  const filtros = document.getElementById('filtros');
  const filtroEstado = document.getElementById('filtro-estado');
  const filtroAula = document.getElementById('filtro-aula');
  const filtroCategoria = document.getElementById('filtro-categoria');
  const cuerpo = document.getElementById('solicitudes');
  const mensaje = document.getElementById('mensaje');

  // Acción disponible según el estado actual
  const ACCIONES = {
    'Pendiente': { estado: 'En proceso', texto: 'Iniciar reparación' },
    'En proceso': { estado: 'Resuelta', texto: 'Marcar resuelta' },
  };

  function mostrarMensaje(tipo, texto) {
    mensaje.className = `mensaje mensaje-${tipo}`;
    mensaje.textContent = texto;
    mensaje.hidden = false;
  }

  async function cargarFiltros() {
    const [aulas, categorias] = await Promise.all([
      Api.obtener('/api/catalogos/aulas'),
      Api.obtener('/api/catalogos/categorias'),
    ]);
    aulas.forEach((a) => filtroAula.append(new Option(`${a.codigo} · ${a.nombre}`, a.id)));
    categorias.forEach((c) => filtroCategoria.append(new Option(c.nombre, c.id)));
  }

  function consulta() {
    const p = new URLSearchParams();
    if (filtroEstado.value) p.set('estado', filtroEstado.value);
    if (filtroAula.value) p.set('aulaId', filtroAula.value);
    if (filtroCategoria.value) p.set('categoriaId', filtroCategoria.value);
    const q = p.toString();
    return q ? `/api/solicitudes?${q}` : '/api/solicitudes';
  }

  function celda(fila, contenido, etiqueta, clase) {
    const td = document.createElement('td');
    td.dataset.etiqueta = etiqueta;
    if (clase) td.className = clase;
    if (contenido instanceof Node) td.append(contenido); else td.textContent = contenido;
    fila.append(td);
    return td;
  }

  // "A-101 · Aula 101" → código y nombre por separado
  function aulaEnPartes(texto) {
    const [codigo, ...resto] = String(texto).split(' · ');
    const frag = document.createDocumentFragment();
    const chip = document.createElement('span');
    chip.className = 'aula-codigo';
    chip.textContent = codigo;
    frag.append(chip);
    if (resto.length) {
      const nombre = document.createElement('small');
      nombre.className = 'secundario';
      nombre.textContent = resto.join(' · ');
      frag.append(nombre);
    }
    return frag;
  }

  function texto(principal, secundario) {
    const div = document.createElement('div');
    div.append(principal);
    if (secundario) {
      const small = document.createElement('small');
      small.className = 'secundario';
      small.textContent = secundario;
      div.append(small);
    }
    return div;
  }

  function pintar(solicitudes) {
    cuerpo.innerHTML = '';
    if (!solicitudes.length) {
      const fila = cuerpo.insertRow();
      const td = fila.insertCell();
      td.colSpan = 7;
      td.className = 'vacio';
      td.textContent = 'No hay averías con estos filtros. Cambia el estado, el aula o el equipo para ver otras.';
      return;
    }

    solicitudes.forEach((s) => {
      const fila = document.createElement('tr');
      fila.dataset.id = s.id;
      fila.dataset.prioridad = s.prioridad;
      fila.dataset.estado = s.estado;
      celda(fila, `#${s.id}`, 'N.º', 'numero');
      celda(fila, Formato.etiqueta('prioridad', s.prioridad), 'Prioridad');
      celda(fila, aulaEnPartes(s.aula), 'Aula');

      const averia = document.createElement('strong');
      averia.textContent = s.categoria;
      const detalle = texto(averia, null);
      const desc = document.createElement('div');
      desc.textContent = s.descripcion;
      const impacto = document.createElement('small');
      impacto.className = 'secundario';
      impacto.textContent = s.impacto;
      detalle.append(desc, impacto);
      celda(fila, detalle, 'Avería', 'descripcion');

      celda(fila, texto(Formato.fecha(s.fechaReporte), s.reportadoPor), 'Reportada');
      celda(fila, Formato.etiqueta('estado', s.estado), 'Estado', 'estado-celda');

      const accion = ACCIONES[s.estado];
      if (accion) {
        const boton = document.createElement('button');
        boton.type = 'button';
        boton.className = s.estado === 'Pendiente' ? 'boton-principal boton-pequeno' : 'boton-principal boton-azul boton-pequeno';
        boton.textContent = accion.texto;
        boton.addEventListener('click', () => cambiarEstado(s, accion.estado, boton));
        celda(fila, boton, 'Acción', 'accion');
      } else {
        const resuelta = document.createElement('small');
        resuelta.className = 'secundario';
        resuelta.textContent = `Resuelta el ${Formato.fecha(s.fechaResolucion)}`;
        celda(fila, resuelta, 'Acción', 'accion');
      }
      cuerpo.append(fila);
    });
  }

  async function actualizarResumen() {
    const activas = await Api.obtener('/api/solicitudes?estado=activas');
    const contar = (f) => activas.filter(f).length;
    const alta = contar((s) => s.prioridad === 'Alta');
    const media = contar((s) => s.prioridad === 'Media');
    const baja = contar((s) => s.prioridad === 'Baja');
    const total = activas.length;
    document.getElementById('total-activas').textContent = total === 0
      ? 'No hay averías por atender.'
      : `${total} ${total === 1 ? 'avería por atender' : 'averías por atender'}`;
    document.getElementById('total-alta').textContent = alta;
    document.getElementById('total-media').textContent = media;
    document.getElementById('total-baja').textContent = baja;
    document.getElementById('total-proceso').textContent = contar((s) => s.estado === 'En proceso');
    const ancho = (n) => (total ? `${(n / total) * 100}%` : '0');
    document.getElementById('barra-alta').style.width = ancho(alta);
    document.getElementById('barra-media').style.width = ancho(media);
    document.getElementById('barra-baja').style.width = ancho(baja);
  }

  async function cargar() {
    try {
      const [lista] = await Promise.all([Api.obtener(consulta()), actualizarResumen()]);
      pintar(lista);
    } catch (error) {
      mostrarMensaje('error', error.message);
    }
  }

  async function cambiarEstado(solicitud, nuevoEstado, boton) {
    boton.disabled = true;
    try {
      const r = await Api.enviar(`/api/solicitudes/${solicitud.id}/estado`, 'PATCH', { estado: nuevoEstado });
      if (r.ok) {
        mostrarMensaje('exito', r.datos.estado === 'Resuelta'
          ? `Solicitud #${solicitud.id} resuelta: ${solicitud.categoria} en ${solicitud.aula}.`
          : `Solicitud #${solicitud.id} en reparación: ${solicitud.categoria} en ${solicitud.aula}.`);
      } else {
        mostrarMensaje('error', r.datos?.errores?.join(' ') || `Error ${r.estado} al cambiar el estado.`);
      }
    } catch (error) {
      mostrarMensaje('error', error.message);
    }
    await cargar();
  }

  [filtroEstado, filtroAula, filtroCategoria].forEach((s) => s.addEventListener('change', cargar));
  filtros.addEventListener('reset', () => setTimeout(cargar));
  filtros.addEventListener('submit', (e) => e.preventDefault());

  Sesion.exigir('Mantenimiento')
    .then(() => cargarFiltros().catch((e) => mostrarMensaje('error', e.message)).finally(cargar))
    .catch((e) => mostrarMensaje('error', e.message));
})();
