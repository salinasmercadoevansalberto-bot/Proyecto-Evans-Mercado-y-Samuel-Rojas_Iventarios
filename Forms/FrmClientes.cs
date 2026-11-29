using Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios.Clases;
using Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios.Metodos;
using System;
using System.Net.Mail;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios
{
    [System.ComponentModel.DesignerCategory("Form")]
    public partial class FrmClientes : Form
    {
        private readonly BaseDatosCliente _baseDatosCliente = new BaseDatosCliente();

        // Cliente que se está editando (el que se eligió en la tabla). Null = ninguno.
        private Cliente? _seleccionado;

        public FrmClientes()
        {
            InitializeComponent();

            // Tamaños máximos según la tabla Clientes.
            txtNombre.MaxLength = 100;
            txtCedula.MaxLength = 30;
            txtTelefono.MaxLength = 20;
            txtCorreo.MaxLength = 100;
            txtDireccion.MaxLength = 200;
            txtBuscar.MaxLength = 100;

            // Eventos conectados desde código para no tocar el diseñador.
            // (Load, txtNombre.TextChanged, label10.Click y btnRetroceder.Click ya están conectados en el diseñador.)
            btnGuardar.Click += btnGuardar_Click;
            btnModificar.Click += btnModificar_Click;
            btnEliminar.Click += btnEliminar_Click;
            btnLimpiar.Click += btnLimpiar_Click;
            txtBuscar.TextChanged += txtBuscar_TextChanged;
            dgvClientes.CellClick += dgvClientes_CellClick;
        }

        // ---------------------------------------------------------------
        // Carga inicial
        // ---------------------------------------------------------------
        private void FrmClientes_Load(object sender, EventArgs e)
        {
            dgvClientes.ReadOnly = true;
            dgvClientes.AllowUserToAddRows = false;
            dgvClientes.AllowUserToDeleteRows = false;
            dgvClientes.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvClientes.MultiSelect = false;
            dgvClientes.AutoGenerateColumns = false;
            dgvClientes.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            CargarClientes();
        }

        // Carga los clientes activos; si hay texto en el buscador filtra por nombre o cédula.
        private void CargarClientes()
        {
            try
            {
                List<Cliente> clientes = _baseDatosCliente.Listar(soloActivos: true);

                string filtro = txtBuscar.Text.Trim();
                if (filtro.Length > 0)
                {
                    clientes = clientes
                        .Where(c => c.Nombre.Contains(filtro, StringComparison.CurrentCultureIgnoreCase)
                                 || (c.Cedula?.Contains(filtro, StringComparison.CurrentCultureIgnoreCase) ?? false))
                        .ToList();
                }

                dgvClientes.Rows.Clear();
                foreach (Cliente cliente in clientes)
                {
                    int fila = dgvClientes.Rows.Add(
                        cliente.Nombre,
                        cliente.Cedula ?? string.Empty,
                        cliente.Telefono ?? string.Empty,
                        cliente.Correo ?? string.Empty,
                        cliente.Direccion ?? string.Empty);

                    dgvClientes.Rows[fila].Tag = cliente;
                }

                dgvClientes.ClearSelection();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("cargar los clientes", ex);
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
                Cliente cliente = CrearCliente();

                if (cliente.Cedula != null)
                {
                    Cliente? existente = _baseDatosCliente.ObtenerPorCedula(cliente.Cedula);
                    if (existente != null)
                    {
                        if (!existente.Estado)
                        {
                            OfrecerReactivar(existente);
                        }
                        else
                        {
                            MostrarAviso(
                                $"Ya existe un cliente con esa cédula:\n\n{existente.Nombre}",
                                "Cédula duplicada");
                            txtCedula.Focus();
                            txtCedula.SelectAll();
                        }
                        return;
                    }
                }

                _baseDatosCliente.Registrar(cliente);
                MostrarClienteGuardado("Cliente registrado correctamente", cliente);
                LimpiarCampos();
                CargarClientes();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("registrar el cliente", ex);
            }
        }

        private void btnModificar_Click(object? sender, EventArgs e)
        {
            if (_seleccionado == null)
            {
                MostrarAviso("Seleccione un cliente de la tabla para modificar.", "Validación");
                return;
            }

            if (!ValidarDatos())
            {
                return;
            }

            try
            {
                Cliente cliente = CrearCliente();
                cliente.IdCliente = _seleccionado.IdCliente;

                if (cliente.Cedula != null)
                {
                    Cliente? existente = _baseDatosCliente.ObtenerPorCedula(cliente.Cedula);
                    if (existente != null && existente.IdCliente != cliente.IdCliente)
                    {
                        MostrarAviso(
                            $"Ya existe otro cliente con esa cédula:\n\n{existente.Nombre}" +
                            (existente.Estado ? string.Empty : "\n(está desactivado)"),
                            "Cédula duplicada");
                        txtCedula.Focus();
                        txtCedula.SelectAll();
                        return;
                    }
                }

                if (!_baseDatosCliente.Modificar(cliente))
                {
                    MostrarAviso("El cliente seleccionado ya no existe.", "Clientes");
                    LimpiarCampos();
                    CargarClientes();
                    return;
                }

                MostrarClienteGuardado("Cliente modificado correctamente", cliente);
                LimpiarCampos();
                CargarClientes();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("modificar el cliente", ex);
            }
        }

        // Desactiva el cliente para conservar el historial de ventas.
        private void btnEliminar_Click(object? sender, EventArgs e)
        {
            if (_seleccionado == null)
            {
                MostrarAviso("Seleccione un cliente de la tabla para desactivar.", "Validación");
                return;
            }

            DialogResult respuesta = MessageBox.Show(
                $"¿Desea desactivar al cliente \"{_seleccionado.Nombre}\"?\n\n" +
                "Dejará de aparecer en la lista, pero se conservan sus ventas registradas.",
                "Confirmar desactivación", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (respuesta != DialogResult.Yes)
            {
                return;
            }

            try
            {
                if (!_baseDatosCliente.Desactivar(_seleccionado.IdCliente))
                {
                    MostrarAviso("El cliente seleccionado ya no existe.", "Clientes");
                }
                else
                {
                    MessageBox.Show("Cliente desactivado correctamente.", "Clientes",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                LimpiarCampos();
                CargarClientes();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("desactivar el cliente", ex);
            }
        }

        // Si la cédula pertenece a un cliente desactivado, se ofrece reactivarlo.
        private void OfrecerReactivar(Cliente existente)
        {
            DialogResult respuesta = MessageBox.Show(
                $"Ya existe un cliente desactivado con esa cédula:\n\n{existente.Nombre}\n\n" +
                "¿Desea reactivarlo?",
                "Cliente desactivado", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (respuesta != DialogResult.Yes)
            {
                return;
            }

            if (_baseDatosCliente.Activar(existente.IdCliente))
            {
                MessageBox.Show(
                    "Cliente reactivado correctamente. Puede seleccionarlo en la tabla para modificar sus datos.",
                    "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LimpiarCampos();
                CargarClientes();
            }
            else
            {
                MostrarAviso("El cliente ya no existe.", "Clientes");
            }
        }

        // ---------------------------------------------------------------
        // Tabla, búsqueda y limpieza
        // ---------------------------------------------------------------
        // Copia a los campos los datos del cliente elegido en la tabla.
        private void dgvClientes_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dgvClientes.Rows[e.RowIndex].Tag is not Cliente cliente)
            {
                return;
            }

            _seleccionado = cliente;
            txtNombre.Text = cliente.Nombre;
            txtCedula.Text = cliente.Cedula ?? string.Empty;
            txtTelefono.Text = cliente.Telefono ?? string.Empty;
            txtCorreo.Text = cliente.Correo ?? string.Empty;
            txtDireccion.Text = cliente.Direccion ?? string.Empty;
        }

        // Filtra la tabla mientras se escribe.
        private void txtBuscar_TextChanged(object? sender, EventArgs e)
        {
            CargarClientes();
        }

        private void btnLimpiar_Click(object? sender, EventArgs e)
        {
            LimpiarCampos();
            CargarClientes();
        }

        private void LimpiarCampos()
        {
            _seleccionado = null;
            txtNombre.Clear();
            txtCedula.Clear();
            txtTelefono.Clear();
            txtCorreo.Clear();
            txtDireccion.Clear();
            errorProvider1.Clear();
            dgvClientes.ClearSelection();
            txtNombre.Focus();
        }

        // Muestra el icono de error junto al nombre mientras esté vacío.
        // (Reemplaza la llamada a ErrorProvider_Metodos.MostrarErrorNombre, que lanzaba NotImplementedException.)
        private void txtNombre_TextChanged(object sender, EventArgs e)
        {
            errorProvider1.SetError(
                txtNombre,
                string.IsNullOrWhiteSpace(txtNombre.Text) ? "El nombre es obligatorio." : string.Empty);
        }

        // ---------------------------------------------------------------
        // Validaciones y creación del objeto
        // ---------------------------------------------------------------
        private bool ValidarDatos()
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                MostrarValidacion("Ingrese el nombre completo del cliente.", txtNombre);
                return false;
            }

            if (txtNombre.Text.Trim().Length > 100)
            {
                MostrarValidacion("El nombre no puede superar los 100 caracteres.", txtNombre);
                return false;
            }

            if (txtCedula.Text.Trim().Length > 30)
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
        private Cliente CrearCliente()
        {
            return new Cliente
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
        private void btnRetroceder_Click(object sender, EventArgs e)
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
                    MessageBox.Show("Puede continuar editando al cliente.",
                        "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            // 2) Se cierra el formulario y se vuelve al menú.
            Funcion_de_Regreso_Boton.Regreso(this);

            // 3) Mensaje final.
            MessageBox.Show("Ha regresado al menú principal.",
                "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // El diseñador conecta este evento a label10; se deja vacío para que compile.
        private void label10_Click(object sender, EventArgs e)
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

        private static void MostrarClienteGuardado(string mensaje, Cliente cliente)
        {
            string detalle = $"{mensaje}.\n\n" +
                $"Nombre: {cliente.Nombre}\n" +
                $"Cédula: {cliente.Cedula ?? "Sin cédula"}\n" +
                $"Teléfono: {cliente.Telefono ?? "Sin teléfono"}\n" +
                $"Correo: {cliente.Correo ?? "Sin correo"}\n" +
                $"Dirección: {cliente.Direccion ?? "Sin dirección"}";

            MessageBox.Show(detalle, "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
