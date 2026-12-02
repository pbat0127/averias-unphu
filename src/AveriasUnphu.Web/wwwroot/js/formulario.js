// Formulario de reporte de averías (perfil Reportante).
// Tarea 2.3: carga los catálogos y valida los campos.
// Tarea 2.5: se conecta con la validación de duplicados del backend:
//   - al elegir aula y equipo, avisa si ya hay una solicitud activa (y desactiva el envío);
//   - al enviar, registra la avería o muestra la vista de bloqueo con la solicitud vigente.
// Quien reporta es el usuario de la sesión: el servidor lo toma de la sesión, no del formulario.
(() => {
  const formulario = document.getElementById('formulario-reporte');
  const reporte = document.getElementById('reporte');
  const selectAula = document.getElementById('aula');
  const selectCategoria = document.getElementById('categoria');
  const descripcion = document.getElementById('descripcion');
  const contador = document.getElementById('contador');
  const mensaje = document.getElementById('mensaje');
  const botonEnviar = document.getElementById('boton-enviar');
  const placa = document.getElementById('placa');
  const aulas = new Map();
  let consultaActual = 0;

  function mostrarMensaje(tipo, titulo, texto) {
    mensaje.className = `mensaje mensaje-${tipo}`;
    mensaje.innerHTML = '';
    const h2 = document.createElement('h2');
    h2.textContent = titulo;
    const p = document.createElement('p');
    p.textContent = texto;
    mensaje.append(h2, p);
    mensaje.hidden = false;
  }

  function ocultarMensaje() {
    mensaje.hidden = true;
  }

  // La placa muestra el aula elegida como el letrero de su puerta.
  function pintarPlaca() {
    const aula = aulas.get(Number(selectAula.value));
    placa.innerHTML = '';
    const icono = document.createElement('div');
    icono.className = 'placa__icono';
    icono.innerHTML = '<svg class="icono" viewBox="0 0 24 24" aria-hidden="true"><path d="M14 6v15H3v-2h2V3h9v1h5v15h2v2h-4V6h-3zm-4 5v2h2v-2h-2z"/></svg>';
    icono.append(aula ? (aula.tipo === 'Laboratorio' ? 'Laboratorio seleccionado' : 'Aula seleccionada') : 'Aula o laboratorio');
    const codigo = document.createElement('div');
    codigo.className = 'placa__codigo';
    const nombre = document.createElement('div');
    nombre.className = 'placa__nombre';
    placa.classList.toggle('placa--vacia', !aula);
    if (!aula) {
      codigo.textContent = '—';
      nombre.textContent = 'Elige un aula para ver aquí si ya tiene averías reportadas.';
      placa.append(icono, codigo, nombre);
      return;
    }
    codigo.textContent = aula.codigo;
    nombre.textContent = aula.nombre;
    const edificio = document.createElement('div');
    edificio.className = 'placa__edificio';
    edificio.textContent = aula.edificio;
    placa.append(icono, codigo, nombre, edificio);
  }

  async function cargarCatalogos() {
    try {
      const [listaAulas, categorias] = await Promise.all([
        Api.obtener('/api/catalogos/aulas'),
        Api.obtener('/api/catalogos/categorias'),
      ]);

      // Aulas y laboratorios agrupados por tipo
      selectAula.innerHTML = '';
      selectAula.append(new Option('Elige el aula o laboratorio', ''));
      ['Aula', 'Laboratorio'].forEach((tipo) => {
        const grupo = document.createElement('optgroup');
        grupo.label = tipo === 'Aula' ? 'Aulas' : 'Laboratorios';
        listaAulas.filter((a) => a.tipo === tipo).forEach((a) => {
          aulas.set(a.id, a);
          grupo.append(new Option(`${a.codigo}, ${a.nombre}`, a.id));
        });
        if (grupo.children.length) selectAula.append(grupo);
      });

      selectCategoria.innerHTML = '';
      selectCategoria.append(new Option('Elige el equipo', ''));
      categorias.forEach((c) => selectCategoria.append(new Option(c.nombre, c.id)));
    } catch (error) {
      mostrarMensaje('error', 'No se pudieron cargar las aulas y los equipos', error.message);
    }
  }

  function leerDatos() {
    const impacto = formulario.querySelector('input[name="impacto"]:checked');
    return {
      aulaId: Number(selectAula.value) || 0,
      categoriaId: Number(selectCategoria.value) || 0,
      impacto: impacto ? impacto.value : '',
      descripcion: descripcion.value.trim(),
    };
  }

  function marcar(idCampo, invalido) {
    document.getElementById(idCampo).classList.toggle('invalido', invalido);
    return !invalido;
  }

  function validar(datos) {
    const resultados = [
      marcar('campo-aula', !datos.aulaId),
      marcar('campo-categoria', !datos.categoriaId),
      marcar('campo-impacto', !datos.impacto),
      marcar('campo-descripcion', !datos.descripcion),
    ];
    return resultados.every(Boolean);
  }

  function permitirEnvio(permitido) {
    botonEnviar.disabled = !permitido;
  }

  // Pregunta al backend si ya hay una solicitud activa para el aula y el equipo elegidos.
  async function revisarDuplicado() {
    const aulaId = Number(selectAula.value);
    const categoriaId = Number(selectCategoria.value);
    const consulta = ++consultaActual;
    VistaBloqueo.ocultar();
    permitirEnvio(true);
    if (!aulaId || !categoriaId) return;

    try {
      const r = await Api.obtener(`/api/solicitudes/validar?aulaId=${aulaId}&categoriaId=${categoriaId}`);
      if (consulta !== consultaActual) return; // el usuario ya cambió la selección
      if (r.duplicada) {
        VistaBloqueo.alertar(r.vigente);
        permitirEnvio(false);
      }
    } catch {
      // Si la consulta falla, el backend vuelve a validar al enviar.
    }
  }

  async function enviarReporte(datos) {
    permitirEnvio(false);
    try {
      const r = await Api.enviar('/api/solicitudes', 'POST', datos);
      if (r.estado === 201) {
        const s = r.datos;
        formulario.reset();
        mostrarMensaje('exito', `Avería reportada como solicitud #${s.id}`,
          `${s.categoria} en ${s.aula}. Prioridad asignada: ${s.prioridad}. Mantenimiento ya la tiene en su bandeja.`);
        mensaje.scrollIntoView({ block: 'nearest' });
      } else if (r.estado === 409) {
        reporte.classList.add('reporte--bloqueado');
        VistaBloqueo.bloquear(r.datos.vigente);
      } else if (r.estado === 400) {
        mostrarMensaje('error', 'Revisa los datos del reporte', r.datos.errores.join(' '));
      } else {
        mostrarMensaje('error', 'No se pudo reportar la avería', `El servidor respondió con el error ${r.estado}. Inténtalo de nuevo.`);
      }
    } catch (error) {
      mostrarMensaje('error', 'No se pudo reportar la avería', error.message);
    } finally {
      permitirEnvio(true);
    }
  }

  formulario.addEventListener('submit', async (evento) => {
    evento.preventDefault();
    ocultarMensaje();
    const datos = leerDatos();
    if (!validar(datos)) return;
    await enviarReporte(datos);
  });

  formulario.addEventListener('reset', () => {
    formulario.querySelectorAll('.invalido').forEach((c) => c.classList.remove('invalido'));
    VistaBloqueo.ocultar();
    permitirEnvio(true);
    setTimeout(() => { contador.textContent = '0'; pintarPlaca(); });
  });

  selectAula.addEventListener('change', () => { pintarPlaca(); revisarDuplicado(); });
  selectCategoria.addEventListener('change', revisarDuplicado);

  // Desde la vista de bloqueo: volver al formulario vacío.
  VistaBloqueo.alPedirOtraAveria(() => {
    reporte.classList.remove('reporte--bloqueado');
    ocultarMensaje();
    formulario.reset();
    selectAula.focus();
  });

  descripcion.addEventListener('input', () => {
    contador.textContent = descripcion.value.length;
  });

  Sesion.exigir('Reportante').then(cargarCatalogos)
    .catch((error) => mostrarMensaje('error', 'No se pudo abrir el formulario', error.message));
})();
