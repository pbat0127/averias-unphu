// Bandeja de seguimiento del perfil Mantenimiento (tarea 3.3). Solo la ve el perfil Mantenimiento.
// Lista las solicitudes por prioridad, filtra por estado, aula y equipo, y avanza el estado:
// Pendiente → En proceso → Resuelta. Al resolver, el técnico puede dejar un comentario.
// Una solicitud activa también se puede desestimar, siempre con la razón.
(() => {
  const filtros = document.getElementById('filtros');
  const filtroEstado = document.getElementById('filtro-estado');
  const filtroAula = document.getElementById('filtro-aula');
  const filtroCategoria = document.getElementById('filtro-categoria');
  const cuerpo = document.getElementById('solicitudes');
  const mensaje = document.getElementById('mensaje');

  // Acción principal según el estado actual
  const ACCIONES = {
    'Pendiente': { estado: 'En proceso', texto: 'Iniciar reparación' },
    'En proceso': { estado: 'Resuelta', texto: 'Marcar resuelta' },
  };
  const MINIMO_RAZON = 10;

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

  // "202101 · Laboratorio de informática" → código y nombre por separado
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

      const fecha = document.createElement('span');
      fecha.className = 'fecha';
      fecha.textContent = Formato.fecha(s.fechaReporte);
      celda(fila, texto(fecha, s.reportadoPor), 'Reportada');
      celda(fila, Formato.etiqueta('estado', s.estado), 'Estado', 'estado-celda');

      if (s.fechaResolucion) detalle.append(notaDeCierre(s));

      const accion = ACCIONES[s.estado];
      if (accion) {
        const acciones = document.createElement('div');
        acciones.className = 'acciones-fila';
        const boton = document.createElement('button');
        boton.type = 'button';
        boton.className = s.estado === 'Pendiente' ? 'boton-principal boton-pequeno' : 'boton-principal boton-azul boton-pequeno';
        boton.textContent = accion.texto;
        boton.addEventListener('click', () => (accion.estado === 'Resuelta'
          ? Cierre.abrir(s, 'Resuelta')
          : cambiarEstado(s, accion.estado, null, boton)));
        const desestimar = document.createElement('button');
        desestimar.type = 'button';
        desestimar.className = 'boton-texto boton-pequeno';
        desestimar.textContent = 'Desestimar';
        desestimar.addEventListener('click', () => Cierre.abrir(s, 'Desestimada'));
        acciones.append(boton, desestimar);
        celda(fila, acciones, 'Acción', 'accion');
      } else {
        celda(fila, '', 'Acción', 'accion'); // cerrada: la nota de cierre ya dice cuándo y quién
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

  // Comentario del técnico al cerrar: qué se hizo o por qué se desestimó, y quién la cerró.
  function notaDeCierre(s) {
    const nota = document.createElement('div');
    nota.className = `nota-cierre nota-cierre--${s.estado === 'Desestimada' ? 'desestimada' : 'resuelta'}`;
    const titulo = document.createElement('strong');
    titulo.textContent = s.estado === 'Desestimada' ? 'Razón para desestimar' : 'Comentario de cierre';
    const texto = document.createElement('p');
    texto.textContent = s.comentarioCierre || 'Sin comentario.';
    nota.append(titulo, texto);
    const quien = document.createElement('small');
    quien.textContent = s.cerradaPor
      ? `${s.cerradaPor}, ${Formato.fecha(s.fechaResolucion)}`
      : Formato.fecha(s.fechaResolucion);
    nota.append(quien);
    return nota;
  }

  const MENSAJES = {
    'En proceso': (s) => `Solicitud #${s.id} en reparación: ${s.categoria} en ${s.aula}.`,
    'Resuelta': (s) => `Solicitud #${s.id} resuelta: ${s.categoria} en ${s.aula}.`,
    'Desestimada': (s) => `Solicitud #${s.id} desestimada. El aula y el equipo quedan libres para un nuevo reporte.`,
  };

  // Devuelve null si se cambió, o el texto del error.
  async function cambiarEstado(solicitud, nuevoEstado, comentario, boton) {
    if (boton) boton.disabled = true;
    let error = null;
    try {
      const r = await Api.enviar(`/api/solicitudes/${solicitud.id}/estado`, 'PATCH', { estado: nuevoEstado, comentario });
      if (r.ok) mostrarMensaje('exito', MENSAJES[r.datos.estado](solicitud));
      else error = r.datos?.errores?.join(' ') || `Error ${r.estado} al cambiar el estado.`;
    } catch (e) {
      error = e.message;
    }
    if (error && boton) mostrarMensaje('error', error);
    await cargar();
    return error;
  }

  // Diálogo para cerrar una solicitud: resolver (comentario opcional) o desestimar (razón obligatoria).
  const Cierre = (() => {
    const dialogo = document.getElementById('dialogo-cierre');
    const formulario = document.getElementById('form-cierre');
    const titulo = document.getElementById('cierre-titulo');
    const resumen = document.getElementById('cierre-resumen');
    const etiqueta = document.getElementById('cierre-etiqueta');
    const ayuda = document.getElementById('cierre-ayuda');
    const motivos = document.getElementById('cierre-motivos');
    const comentario = document.getElementById('cierre-comentario');
    const contador = document.getElementById('cierre-contador');
    const error = document.getElementById('cierre-error');
    const campo = document.getElementById('campo-cierre');
    const confirmar = document.getElementById('cierre-confirmar');
    let actual = null;
    let modo = null;

    function mostrarError(texto) {
      error.textContent = texto;
      campo.classList.toggle('invalido', Boolean(texto));
    }

    function abrir(solicitud, estado) {
      actual = solicitud;
      modo = estado;
      const desestimar = estado === 'Desestimada';
      titulo.textContent = desestimar ? `Desestimar la solicitud #${solicitud.id}` : `Marcar resuelta la solicitud #${solicitud.id}`;
      resumen.textContent = `${solicitud.categoria} en ${solicitud.aula}: ${solicitud.descripcion}`;
      etiqueta.textContent = desestimar ? 'Razón para desestimar' : '¿Qué se hizo? (opcional)';
      ayuda.textContent = desestimar
        ? 'La razón queda guardada junto a la solicitud. El aula y el equipo quedan libres para un nuevo reporte.'
        : 'Por ejemplo: se cambió la lámpara del proyector. Queda guardado junto a la solicitud.';
      motivos.hidden = !desestimar;
      comentario.value = '';
      comentario.required = desestimar;
      contador.textContent = '0';
      confirmar.textContent = desestimar ? 'Desestimar solicitud' : 'Marcar resuelta';
      confirmar.className = desestimar ? 'boton-principal boton-peligro' : 'boton-principal';
      mostrarError('');
      dialogo.showModal();
      comentario.focus();
    }

    motivos.addEventListener('click', (e) => {
      const motivo = e.target.closest('button[data-motivo]');
      if (!motivo) return;
      comentario.value = motivo.dataset.motivo;
      contador.textContent = comentario.value.length;
      mostrarError('');
      comentario.focus();
    });

    comentario.addEventListener('input', () => {
      contador.textContent = comentario.value.length;
      if (error.textContent) mostrarError('');
    });

    document.getElementById('cierre-cancelar').addEventListener('click', () => dialogo.close());

    formulario.addEventListener('submit', async (e) => {
      e.preventDefault();
      const texto = comentario.value.trim();
      if (modo === 'Desestimada' && texto.length < MINIMO_RAZON) {
        mostrarError(`Escribe la razón (al menos ${MINIMO_RAZON} caracteres) o elige una de las sugeridas.`);
        comentario.focus();
        return;
      }
      confirmar.disabled = true;
      const fallo = await cambiarEstado(actual, modo, texto || null, null);
      confirmar.disabled = false;
      if (fallo) mostrarError(fallo);
      else dialogo.close();
    });

    return { abrir };
  })();

  [filtroEstado, filtroAula, filtroCategoria].forEach((s) => s.addEventListener('change', cargar));
  filtros.addEventListener('reset', () => setTimeout(cargar));
  filtros.addEventListener('submit', (e) => e.preventDefault());

  Sesion.exigir('Mantenimiento')
    .then(() => cargarFiltros().catch((e) => mostrarMensaje('error', e.message)).finally(cargar))
    .catch((e) => mostrarMensaje('error', e.message));
})();
