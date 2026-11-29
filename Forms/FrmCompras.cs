using Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios.Clases;
using Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios.Metodos;
using System;
using System.Globalization;
using System.Windows.Forms;
// Alias necesario: en el diseñador existe una columna llamada "Producto" que
// ocultaría a la clase Producto dentro de este formulario.
using ClaseProducto = Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios.Clases.Producto;

namespace Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios
{
    [System.ComponentModel.DesignerCategory("Form")]
    public partial class FrmCompras : Form
    {
        // Límites de las columnas DECIMAL de la base de datos.
        private const decimal PrecioMaximo = 99999999.99m;   // DECIMAL(10,2)
        private const decimal TotalMaximo = 9999999999.99m;  // DECIMAL(12,2)

        private readonly BaseDatosCompra _baseDatosCompra = new BaseDatosCompra();
        private readonly BaseDatosProducto _baseDatosProducto = new BaseDatosProducto();
        private readonly BaseDatosProveedor _baseDatosProveedor = new BaseDatosProveedor();

        // Compra que se está armando (todavía no se guarda en la base de datos).
        private Compra _compraActual = new Compra();

        public FrmCompras()
        {
            InitializeComponent();

            txtCantidad.MaxLength = 6;
            txtPrecioCosto.MaxLength = 12;

            // Eventos conectados desde código para no tocar el diseñador.
            // (btnRetroceder.Click y label5.Click ya están conectados en el diseñador.)
            Load += FrmCompras_Load;
            cmbProducto.SelectedIndexChanged += cmbProducto_SelectedIndexChanged;
            cmbNombreProovedor.SelectedIndexChanged += CambioProveedorOFecha;
            txtCompra.Leave += CambioProveedorOFecha;
            btnAgregarProducto.Click += btnAgregarProducto_Click;
            btnQuitarProducto.Click += btnQuitarProducto_Click;
            btnRegistrarCompra.Click += btnRegistrarCompra_Click;
            btnCancelar.Click += btnCancelar_Click;
        }

        // ---------------------------------------------------------------
        // Carga inicial
        // ---------------------------------------------------------------
        private void FrmCompras_Load(object? sender, EventArgs e)
        {
            dgvDetalleCompra.ReadOnly = true;
            dgvDetalleCompra.AllowUserToAddRows = false;
            dgvDetalleCompra.AllowUserToDeleteRows = false;
            dgvDetalleCompra.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvDetalleCompra.MultiSelect = false;
            dgvDetalleCompra.AutoGenerateColumns = false;
            dgvDetalleCompra.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            cmbNombreProovedor.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbProducto.DropDownStyle = ComboBoxStyle.DropDownList;

            txtCompra.Text = DateTime.Today.ToShortDateString();

            CargarProveedores();
            CargarProductos();
            RefrescarDetalle();
        }

        // Carga los proveedores activos.
        private void CargarProveedores()
        {
            try
            {
                cmbNombreProovedor.DataSource = null;
                cmbNombreProovedor.DisplayMember = nameof(Proveedor.CedulaNombre);
                cmbNombreProovedor.ValueMember = nameof(Proveedor.IdProveedor);
                cmbNombreProovedor.DataSource = _baseDatosProveedor.Listar(soloActivos: true);
                cmbNombreProovedor.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("cargar los proveedores", ex);
            }
        }

        // Carga los productos activos (en una compra no importa si hoy no tienen existencias).
        private void CargarProductos()
        {
            try
            {
                cmbProducto.DataSource = null;
                cmbProducto.DisplayMember = nameof(ClaseProducto.CodigoNombre);
                cmbProducto.ValueMember = nameof(ClaseProducto.IdProducto);
                cmbProducto.DataSource = _baseDatosProducto.Listar(soloActivos: true);
                cmbProducto.SelectedIndex = -1;
                txtPrecioCosto.Clear();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("cargar los productos", ex);
            }
        }

        // Al elegir un producto se propone su precio de costo actual.
        private void cmbProducto_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (cmbProducto.SelectedItem is ClaseProducto producto)
            {
                txtPrecioCosto.Text = producto.PrecioCosto.ToString(CultureInfo.CurrentCulture);
            }
        }

        // Si cambia el proveedor o la fecha, se actualiza lo que muestra la tabla.
        private void CambioProveedorOFecha(object? sender, EventArgs e)
        {
            RefrescarDetalle();
        }

        // ---------------------------------------------------------------
        // Detalle de la compra
        // ---------------------------------------------------------------
        private void btnAgregarProducto_Click(object? sender, EventArgs e)
        {
            if (cmbProducto.SelectedItem is not ClaseProducto producto)
            {
                MostrarValidacion("Seleccione un producto.", cmbProducto);
                return;
            }

            if (!int.TryParse(txtCantidad.Text, out int cantidad) || cantidad <= 0)
            {
                MostrarValidacion("La cantidad debe ser un número entero mayor que cero.", txtCantidad);
                return;
            }

            if (!decimal.TryParse(txtPrecioCosto.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal precio) || precio < 0)
            {
                MostrarValidacion("Ingrese un precio de costo válido, mayor o igual que cero.", txtPrecioCosto);
                return;
            }

            precio = decimal.Round(precio, 2);
            if (precio > PrecioMaximo)
            {
                MostrarValidacion($"El precio de costo no puede superar {PrecioMaximo.ToString("N2", CultureInfo.CurrentCulture)}.", txtPrecioCosto);
                return;
            }

            _compraActual.AgregarDetalle(new DetalleCompra(producto.IdProducto, producto.Nombre, cantidad, precio));

            if (_compraActual.Total > TotalMaximo)
            {
                // Se deshace lo agregado: la compra no cabría en la base de datos.
                _compraActual.QuitarDetalle(producto.IdProducto);
                RefrescarDetalle();
                MostrarAviso("El total de la compra superaría el máximo permitido. Reduzca la cantidad o el precio.", "Total demasiado alto");
                return;
            }

            RefrescarDetalle();

            cmbProducto.SelectedIndex = -1;
            txtCantidad.Clear();
            txtPrecioCosto.Clear();
            cmbProducto.Focus();
        }

        private void btnQuitarProducto_Click(object? sender, EventArgs e)
        {
            if (dgvDetalleCompra.SelectedRows.Count == 0
                || !int.TryParse(dgvDetalleCompra.SelectedRows[0].Tag?.ToString(), out int idProducto))
            {
                MostrarAviso("Seleccione un producto del detalle para quitarlo.", "Validación");
                return;
            }

            _compraActual.QuitarDetalle(idProducto);
            RefrescarDetalle();
        }

        // Vuelve a dibujar la tabla y el total a partir de la compra actual.
        private void RefrescarDetalle()
        {
            string proveedor = cmbNombreProovedor.SelectedItem is Proveedor p
                ? p.Nombre
                : "(sin proveedor)";
            string fecha = DateTime.TryParse(txtCompra.Text.Trim(), CultureInfo.CurrentCulture, DateTimeStyles.None, out DateTime f)
                ? f.ToShortDateString()
                : txtCompra.Text.Trim();

            dgvDetalleCompra.Rows.Clear();
            foreach (DetalleCompra detalle in _compraActual.Detalles)
            {
                int fila = dgvDetalleCompra.Rows.Add(
                    proveedor,
                    fecha,
                    detalle.NombreProducto,
                    detalle.Cantidad,
                    detalle.PrecioCosto);
                dgvDetalleCompra.Rows[fila].Tag = detalle.IdProducto;
            }

            dgvDetalleCompra.ClearSelection();
            lblTotal.Text = $"Total: {_compraActual.Total.ToString("C", CultureInfo.CurrentCulture)}";
        }

        // ---------------------------------------------------------------
        // Registrar / cancelar
        // ---------------------------------------------------------------
        private void btnRegistrarCompra_Click(object? sender, EventArgs e)
        {
            if (cmbNombreProovedor.SelectedItem is not Proveedor proveedor)
            {
                MostrarValidacion("Seleccione el proveedor de la compra.", cmbNombreProovedor);
                return;
            }

            if (!ObtenerFechaValida(out DateTime fechaCompra))
            {
                return;
            }

            if (_compraActual.Detalles.Count == 0)
            {
                MostrarAviso("Agregue al menos un producto al detalle antes de registrar la compra.", "Validación");
                return;
            }

            DialogResult respuesta = MessageBox.Show(
                $"¿Desea registrar la compra?\n\n" +
                $"Proveedor: {proveedor.Nombre}\n" +
                $"Fecha: {fechaCompra.ToShortDateString()}\n" +
                $"Productos distintos: {_compraActual.Detalles.Count}\n" +
                $"Total: {_compraActual.Total.ToString("C", CultureInfo.CurrentCulture)}",
                "Confirmar compra", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (respuesta != DialogResult.Yes)
            {
                return;
            }

            try
            {
                _compraActual.IdProveedor = proveedor.IdProveedor;
                _compraActual.NombreProveedor = proveedor.Nombre;
                _compraActual.FechaCompra = fechaCompra;

                decimal total = _compraActual.Total;
                int idCompra = _baseDatosCompra.Registrar(_compraActual);

                MessageBox.Show(
                    $"Compra registrada correctamente.\n\n" +
                    $"N.º de compra: {idCompra}\n" +
                    $"Proveedor: {proveedor.Nombre}\n" +
                    $"Total: {total.ToString("C", CultureInfo.CurrentCulture)}\n\n" +
                    "Las existencias del inventario fueron actualizadas.",
                    "Compras", MessageBoxButtons.OK, MessageBoxIcon.Information);

                ReiniciarCompra();
            }
            catch (InvalidOperationException ex)
            {
                // Lo lanza BaseDatosCompra cuando un producto ya no existe.
                MessageBox.Show(ex.Message, "No se pudo registrar la compra", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                CargarProductos();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("registrar la compra", ex);
            }
        }

        private void btnCancelar_Click(object? sender, EventArgs e)
        {
            if (_compraActual.Detalles.Count > 0)
            {
                DialogResult respuesta = MessageBox.Show(
                    "¿Desea cancelar la compra en curso? Se quitarán todos los productos del detalle.",
                    "Cancelar compra", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (respuesta != DialogResult.Yes)
                {
                    return;
                }
            }

            ReiniciarCompra();
            MessageBox.Show("La compra fue cancelada.", "Compras", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Deja el formulario listo para una compra nueva.
        private void ReiniciarCompra()
        {
            _compraActual = new Compra();
            cmbNombreProovedor.SelectedIndex = -1;
            txtCompra.Text = DateTime.Today.ToShortDateString();
            cmbProducto.SelectedIndex = -1;
            txtCantidad.Clear();
            txtPrecioCosto.Clear();
            RefrescarDetalle();
        }

        // Valida el texto de la fecha: debe ser una fecha real y no futura.
        private bool ObtenerFechaValida(out DateTime fecha)
        {
            if (!DateTime.TryParse(txtCompra.Text.Trim(), CultureInfo.CurrentCulture, DateTimeStyles.None, out fecha))
            {
                MostrarValidacion($"Ingrese una fecha de compra válida (por ejemplo, {DateTime.Today.ToShortDateString()}).", txtCompra);
                return false;
            }

            if (fecha.Date > DateTime.Today)
            {
                MostrarValidacion("La fecha de compra no puede ser posterior a hoy.", txtCompra);
                return false;
            }

            // Si es hoy se guarda también la hora, para ordenar bien las compras del día.
            fecha = fecha.Date == DateTime.Today ? DateTime.Now : fecha.Date;
            return true;
        }

        // ---------------------------------------------------------------
        // Regreso al menú principal (con MessageBox)
        // ---------------------------------------------------------------
        private void btnRetroceder_Click(object sender, EventArgs e)
        {
            // 1) Si hay una compra sin registrar, se pide confirmación.
            if (_compraActual.Detalles.Count > 0)
            {
                DialogResult respuesta = MessageBox.Show(
                    "Hay una compra en curso sin registrar. Si regresa, se perderán los productos agregados.\n\n" +
                    "¿Desea regresar de todas formas?",
                    "Compra sin registrar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (respuesta != DialogResult.Yes)
                {
                    MessageBox.Show("Puede continuar con la compra en curso.",
                        "Compras", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            // 2) Se cierra el formulario y se vuelve al menú.
            Funcion_de_Regreso_Boton.Regreso(this);

            // 3) Mensaje final.
            MessageBox.Show("Ha regresado al menú principal.",
                "Compras", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // El diseñador conecta este evento a label5; se deja vacío para que compile.
        private void label5_Click(object sender, EventArgs e)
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
    }
}