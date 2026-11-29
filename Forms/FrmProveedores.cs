using Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios.Clases;
using Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios.Metodos;
using System;
using System.Net.Mail;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios
{
    [System.ComponentModel.DesignerCategory("Form")]
    public partial class FrmProveedores : Form
    {
        private readonly BaseDatosProveedor _baseDatosProveedor = new BaseDatosProveedor();

        // Proveedor que se está editando (el que se eligió en la tabla). Null = ninguno.
        private Proveedor? _seleccionado;

        public FrmProveedores()
        {
            InitializeComponent();

            // Tamaños máximos según la tabla Proveedores.
            txtNombre.MaxLength = 100;
            txtCedula.MaxLength = 30;
            txtTelefono.MaxLength = 20;
            txtCorreo.MaxLength = 100;
            txtDireccion.MaxLength = 200;
            txtBuscar.MaxLength = 100;

            // Eventos conectados desde código para no tocar el diseñador.
            // (btnRetroceder.Click ya está conectado en el diseñador.)
            Load += FrmProveedores_Load;
            btnGuardar.Click += btnGuardar_Click;
            btnModificar.Click += btnModificar_Click;
            btnEliminar.Click += btnEliminar_Click;
            btnLimpiar.Click += btnLimpiar_Click;
            txtBuscar.TextChanged += txtBuscar_TextChanged;
            dgvProveedores.CellClick += dgvProveedores_CellClick;
        }

        // ---------------------------------------------------------------
        // Carga inicial
        // ---------------------------------------------------------------
        private void FrmProveedores_Load(object? sender, EventArgs e)
        {
            dgvProveedores.ReadOnly = true;
            dgvProveedores.AllowUserToAddRows = false;
            dgvProveedores.AllowUserToDeleteRows = false;
            dgvProveedores.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvProveedores.MultiSelect = false;
            dgvProveedores.AutoGenerateColumns = false;
            dgvProveedores.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            CargarProveedores();
        }

        // Carga los proveedores activos; si hay texto en el buscador filtra por nombre o cédula.
        private void CargarProveedores()
        {
            try
            {
                List<Proveedor> proveedores = _baseDatosProveedor.Listar(soloActivos: true);

                string filtro = txtBuscar.Text.Trim();
                if (filtro.Length > 0)
                {
                    proveedores = proveedores
                        .Where(p => p.Nombre.Contains(filtro, StringComparison.CurrentCultureIgnoreCase)
                                 || (p.Cedula?.Contains(filtro, StringComparison.CurrentCultureIgnoreCase) ?? false))
                        .ToList();
                }

                dgvProveedores.Rows.Clear();
                foreach (Proveedor proveedor in proveedores)
                {
                    int fila = dgvProveedores.Rows.Add(
                        proveedor.Nombre,
                        proveedor.Telefono ?? string.Empty,
                        proveedor.Correo ?? string.Empty,
                        proveedor.Direccion ?? string.Empty);

                    // Se guarda el proveedor completo (incluye la cédula, que no tiene columna).
                    dgvProveedores.Rows[fila].Tag = proveedor;
                }

                dgvProveedores.ClearSelection();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("cargar los proveedores", ex);
            }
        }

        // ---------------------------------------------------------------
        // Guardar / modificar / eliminar
        // ---------------------------------------------------------------
        private void btnGuardar_Click(object? sender, EventArgs e)
        {
            if (!ValidarDatos())
            {
                return;
            }

            try
            {
                Proveedor proveedor = CrearProveedor();

                if (proveedor.Cedula != null)
                {
                    Proveedor? existente = _baseDatosProveedor.ObtenerPorCedula(proveedor.Cedula);
                    if (existente != null)
                    {
                        if (!existente.Estado)
                        {
                            OfrecerReactivar(existente);
                        }
                        else
                        {
                            MostrarAviso(
                                $"Ya existe un proveedor con esa cédula:\n\n{existente.Nombre}",
                                "Cédula duplicada");
                            txtCedula.Focus();
                            txtCedula.SelectAll();
                        }
                        return;
                    }
                }

                _baseDatosProveedor.Registrar(proveedor);
                MostrarProveedorGuardado("Proveedor registrado correctamente", proveedor);
                LimpiarCampos();
                CargarProveedores();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("registrar el proveedor", ex);
            }
        }

        private void btnModificar_Click(object? sender, EventArgs e)
        {
            if (_seleccionado == null)
            {
                MostrarAviso("Seleccione un proveedor de la tabla para modificar.", "Validación");
                return;
            }

            if (!ValidarDatos())
            {
                return;
            }

            try
            {
                Proveedor proveedor = CrearProveedor();
                proveedor.IdProveedor = _seleccionado.IdProveedor;

                if (proveedor.Cedula != null)
                {
                    Proveedor? existente = _baseDatosProveedor.ObtenerPorCedula(proveedor.Cedula);
                    if (existente != null && existente.IdProveedor != proveedor.IdProveedor)
                    {
                        MostrarAviso(
                            $"Ya existe otro proveedor con esa cédula:\n\n{existente.Nombre}" +
                            (existente.Estado ? string.Empty : "\n(está desactivado)"),
                            "Cédula duplicada");
                        txtCedula.Focus();
                        txtCedula.SelectAll();
                        return;
                    }
                }

                if (!_baseDatosProveedor.Modificar(proveedor))
                {
                    MostrarAviso("El proveedor seleccionado ya no existe.", "Proveedores");
                    LimpiarCampos();
                    CargarProveedores();
                    return;
                }

                MostrarProveedorGuardado("Proveedor modificado correctamente", proveedor);
                LimpiarCampos();
                CargarProveedores();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("modificar el proveedor", ex);
            }
        }

        // Desactiva el proveedor para conservar el historial de compras.
        private void btnEliminar_Click(object? sender, EventArgs e)
        {
            if (_seleccionado == null)
            {
                MostrarAviso("Seleccione un proveedor de la tabla para desactivar.", "Validación");
                return;
            }

            DialogResult respuesta = MessageBox.Show(
                $"¿Desea desactivar al proveedor \"{_seleccionado.Nombre}\"?\n\n" +
                "Dejará de aparecer en la lista, pero se conservan sus compras registradas.",
                "Confirmar desactivación", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (respuesta != DialogResult.Yes)
            {
                return;
            }

            try
            {
                if (!_baseDatosProveedor.Desactivar(_seleccionado.IdProveedor))
                {
                    MostrarAviso("El proveedor seleccionado ya no existe.", "Proveedores");
                }
                else
                {
                    MessageBox.Show("Proveedor desactivado correctamente.", "Proveedores",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                LimpiarCampos();
                CargarProveedores();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("desactivar el proveedor", ex);
            }
        }

        // Si la cédula pertenece a un proveedor desactivado, se ofrece reactivarlo.
        private void OfrecerReactivar(Proveedor existente)
        {
            DialogResult respuesta = MessageBox.Show(
                $"Ya existe un proveedor desactivado con esa cédula:\n\n{existente.Nombre}\n\n" +
                "¿Desea reactivarlo?",
                "Proveedor desactivado", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (respuesta != DialogResult.Yes)
            {
                return;
            }

            if (_baseDatosProveedor.Activar(existente.IdProveedor))
            {
                MessageBox.Show(
                    "Proveedor reactivado correctamente. Puede seleccionarlo en la tabla para modificar sus datos.",
                    "Proveedores", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LimpiarCampos();
                CargarProveedores();
            }
            else
            {
                MostrarAviso("El proveedor ya no existe.", "Proveedores");
            }
        }

        // ---------------------------------------------------------------
        // Tabla, búsqueda y limpieza
        // ---------------------------------------------------------------
        // Copia a los campos los datos del proveedor elegido en la tabla.
        private void dgvProveedores_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dgvProveedores.Rows[e.RowIndex].Tag is not Proveedor proveedor)
            {
                return;
            }

            _seleccionado = proveedor;
            txtNombre.Text = proveedor.Nombre;
            txtCedula.Text = proveedor.Cedula ?? string.Empty;
            txtTelefono.Text = proveedor.Telefono ?? string.Empty;
            txtCorreo.Text = proveedor.Correo ?? string.Empty;
            txtDireccion.Text = proveedor.Direccion ?? string.Empty;
        }

        // Filtra la tabla mientras se escribe.
        private void txtBuscar_TextChanged(object? sender, EventArgs e)
        {
            CargarProveedores();
        }

        private void btnLimpiar_Click(object? sender, EventArgs e)
        {
            LimpiarCampos();
            CargarProveedores();
        }

        private void LimpiarCampos()
        {
            _seleccionado = null;
            txtNombre.Clear();
            txtCedula.Clear();
            txtTelefono.Clear();
            txtCorreo.Clear();
            txtDireccion.Clear();
            dgvProveedores.ClearSelection();
            txtNombre.Focus();
        }

        // ---------------------------------------------------------------
        // Validaciones y creación del objeto
        // ---------------------------------------------------------------
        private bool ValidarDatos()
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                MostrarValidacion("Ingrese el nombre del proveedor.", txtNombre);
                return false;
            }

            if (txtNombre.Text.Trim().Length > 100)
            {
                MostrarValidacion("El nombre no puede superar los 100 caracteres.", txtNombre);
                return false;
            }

            string cedula = txtCedula.Text.Trim();
            if (cedula.Length > 30)
            {
                MostrarValidacion("La cédula no puede superar los 30 caracteres.", txtCedula);
                return false;
            }

            string telefono = txtTelefono.Text.Trim();
            if (telefono.Length > 0)
            {
                bool caracteresValidos = Regex.IsMatch(telefono, @"^[0-9+\-\s()]+$");
                int digitos = telefono.Count(char.IsDigit);
                if (telefono.Length > 20 || !caracteresValidos || digitos < 7)
                {
                    MostrarValidacion(
                        "El teléfono debe tener al menos 7 dígitos y solo puede contener números, espacios, +, - y paréntesis.",
                        txtTelefono);
                    return false;
                }
            }

            string correo = txtCorreo.Text.Trim();
            if (correo.Length > 0 && (correo.Length > 100 || !CorreoValido(correo)))
            {
                MostrarValidacion("Ingrese un correo electrónico válido (máximo 100 caracteres).", txtCorreo);
                return false;
            }

            if (txtDireccion.Text.Trim().Length > 200)
            {
                MostrarValidacion("La dirección no puede superar los 200 caracteres.", txtDireccion);
                return false;
            }

            return true;
        }

        private static bool CorreoValido(string correo)
        {
            try
            {
                return new MailAddress(correo).Address == correo;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // Los campos opcionales vacíos se guardan como NULL.
        private Proveedor CrearProveedor()
        {
            return new Proveedor
            {
                Nombre = txtNombre.Text.Trim(),
                Cedula = TextoONulo(txtCedula.Text),
                Telefono = TextoONulo(txtTelefono.Text),
                Correo = TextoONulo(txtCorreo.Text),
                Direccion = TextoONulo(txtDireccion.Text),
                Estado = true
            };
        }

        private static string? TextoONulo(string texto)
        {
            string limpio = texto.Trim();
            return limpio.Length == 0 ? null : limpio;
        }

        // ---------------------------------------------------------------
        // Regreso al menú principal (con MessageBox)
        // ---------------------------------------------------------------
        private void btnRetroceder_Click_1(object sender, EventArgs e)
        {
            // 1) Si hay datos escritos sin guardar, se pide confirmación.
            bool hayDatos = new[] { txtNombre, txtCedula, txtTelefono, txtCorreo, txtDireccion }
                .Any(t => !string.IsNullOrWhiteSpace(t.Text));

            if (hayDatos)
            {
                DialogResult respuesta = MessageBox.Show(
                    "Hay datos escritos que no se han guardado. Si regresa, se perderán.\n\n" +
                    "¿Desea regresar de todas formas?",
                    "Datos sin guardar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (respuesta != DialogResult.Yes)
                {
                    MessageBox.Show("Puede continuar editando al proveedor.",
                        "Proveedores", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            // 2) Se cierra el formulario y se vuelve al menú.
            Funcion_de_Regreso_Boton.Regreso(this);

            // 3) Mensaje final.
            MessageBox.Show("Ha regresado al menú principal.",
                "Proveedores", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // El diseñador conecta este evento al cuadro de dirección; se deja vacío para que compile.
        private void txtCedula_TextChanged(object sender, EventArgs e)
        {
        }

        // ---------------------------------------------------------------
        // Mensajes reutilizables (mismo estilo que FrmProductos)
        // ---------------------------------------------------------------
        private static void MostrarValidacion(string mensaje, Control control)
        {
            MessageBox.Show(mensaje, "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            control.Focus();
        }

        private static void MostrarAviso(string mensaje, string titulo)
        {
            MessageBox.Show(mensaje, titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private static void MostrarErrorOperacion(string operacion, Exception excepcion)
        {
            MessageBox.Show($"No se pudo {operacion}: {excepcion.Message}",
                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private static void MostrarProveedorGuardado(string mensaje, Proveedor proveedor)
        {
            string detalle = $"{mensaje}.\n\n" +
                $"Nombre: {proveedor.Nombre}\n" +
                $"Cédula: {proveedor.Cedula ?? "Sin cédula"}\n" +
                $"Teléfono: {proveedor.Telefono ?? "Sin teléfono"}\n" +
                $"Correo: {proveedor.Correo ?? "Sin correo"}\n" +
                $"Dirección: {proveedor.Direccion ?? "Sin dirección"}";

            MessageBox.Show(detalle, "Proveedores", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}

