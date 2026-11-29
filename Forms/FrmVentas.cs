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
    public partial class FrmVentas : Form
    {
        private readonly BaseDatosVenta _baseDatosVenta = new BaseDatosVenta();
        private readonly BaseDatosProducto _baseDatosProducto = new BaseDatosProducto();
        private readonly BaseDatosCliente _baseDatosCliente = new BaseDatosCliente();

        // Venta que se está armando (todavía no se guarda en la base de datos).
        private Venta _ventaActual = new Venta();

        public FrmVentas()
        {
            InitializeComponent();

            // Eventos conectados desde código para no tocar el diseñador.
            // (btnRetroceder.Click ya está conectado en el diseñador.)
            Load += FrmVentas_Load;
            cmbProducto.SelectedIndexChanged += cmbProducto_SelectedIndexChanged;
            cmbCliente.SelectedIndexChanged += CambioClienteOFecha;
            dtpFechaVenta.ValueChanged += CambioClienteOFecha;
            btnAgregarProducto.Click += btnAgregarProducto_Click;
            btnQuitarProducto.Click += btnQuitarProducto_Click;
            btnRegistrarVenta.Click += btnRegistrarVenta_Click;
            btnCancelar.Click += btnCancelar_Click;
        }

        // ---------------------------------------------------------------
        // Carga inicial
        // ---------------------------------------------------------------
        private void FrmVentas_Load(object? sender, EventArgs e)
        {
            dgvDetalleVenta.ReadOnly = true;
            dgvDetalleVenta.AllowUserToAddRows = false;
            dgvDetalleVenta.AllowUserToDeleteRows = false;
            dgvDetalleVenta.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvDetalleVenta.MultiSelect = false;
            dgvDetalleVenta.AutoGenerateColumns = false;

            cmbCliente.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbProducto.DropDownStyle = ComboBoxStyle.DropDownList;
            txtPrecioVenta.MaxLength = 12;
            nudStockVenta.DecimalPlaces = 0;
            nudStockVenta.Minimum = 1;
            nudStockVenta.Maximum = 100000;
            nudStockVenta.Value = 1;

            CargarClientes();
            CargarProductos();
            RefrescarDetalle();
        }

        // Carga los clientes activos; el primero es "Cliente general" (sin cliente).
        private void CargarClientes()
        {
            try
            {
                List<Cliente> clientes = _baseDatosCliente.Listar(soloActivos: true);
                clientes.Insert(0, new Cliente { IdCliente = 0, Nombre = "Cliente general" });

                cmbCliente.DataSource = null;
                cmbCliente.DisplayMember = nameof(Cliente.CedulaNombre);
                cmbCliente.ValueMember = nameof(Cliente.IdCliente);
                cmbCliente.DataSource = clientes;
                cmbCliente.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("cargar los clientes", ex);
            }
        }

        // Carga los productos activos que tienen existencias.
        private void CargarProductos()
        {
            try
            {
                List<ClaseProducto> productos = _baseDatosProducto
                    .Listar(soloActivos: true)
                    .Where(p => p.Existencias > 0)
                    .ToList();

                cmbProducto.DataSource = null;
                cmbProducto.DisplayMember = nameof(ClaseProducto.CodigoNombre);
                cmbProducto.ValueMember = nameof(ClaseProducto.IdProducto);
                cmbProducto.DataSource = productos;
                cmbProducto.SelectedIndex = -1;
                txtPrecioVenta.Clear();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("cargar los productos", ex);
            }
        }

        // Al elegir un producto se propone su precio de venta.
        private void cmbProducto_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (cmbProducto.SelectedItem is ClaseProducto producto)
            {
                txtPrecioVenta.Text = producto.PrecioVenta.ToString(CultureInfo.CurrentCulture);
            }
        }

        // Si cambia el cliente o la fecha, se actualiza lo que muestra la tabla.
        private void CambioClienteOFecha(object? sender, EventArgs e)
        {
            RefrescarDetalle();
        }

        // ---------------------------------------------------------------
        // Detalle de la venta
        // ---------------------------------------------------------------
        private void btnAgregarProducto_Click(object? sender, EventArgs e)
        {
            if (cmbProducto.SelectedItem is not ClaseProducto producto)
            {
                MostrarValidacion("Seleccione un producto.", cmbProducto);
                return;
            }

            int cantidad = (int)nudStockVenta.Value;
            if (cantidad <= 0)
            {
                MostrarValidacion("La cantidad debe ser mayor que cero.", nudStockVenta);
                return;
            }

            if (!decimal.TryParse(txtPrecioVenta.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal precio) || precio < 0)
            {
                MostrarValidacion("Ingrese un precio de venta válido, mayor o igual que cero.", txtPrecioVenta);
                return;
            }

            // Se suma lo que ya está en el detalle para no pasarse de las existencias.
            int yaAgregado = _ventaActual.Detalles
                .Where(d => d.IdProducto == producto.IdProducto)
                .Sum(d => d.Cantidad);

            if (yaAgregado + cantidad > producto.Existencias)
            {
                MostrarAviso(
                    $"No hay existencias suficientes de \"{producto.Nombre}\".\n\n" +
                    $"Existencias: {producto.Existencias}\n" +
                    $"Ya agregadas a esta venta: {yaAgregado}\n" +
                    $"Cantidad solicitada: {cantidad}",
                    "Existencias insuficientes");
                nudStockVenta.Focus();
                nudStockVenta.Select(0, nudStockVenta.Text.Length);
                return;
            }

            _ventaActual.AgregarDetalle(new DetalleVenta(producto.IdProducto, producto.Nombre, cantidad, precio));
            RefrescarDetalle();

            cmbProducto.SelectedIndex = -1;
            nudStockVenta.Value = nudStockVenta.Minimum;
            txtPrecioVenta.Clear();
            cmbProducto.Focus();
        }

        private void btnQuitarProducto_Click(object? sender, EventArgs e)
        {
            if (dgvDetalleVenta.CurrentRow == null
                || dgvDetalleVenta.CurrentRow.IsNewRow
                || !int.TryParse(dgvDetalleVenta.CurrentRow.Tag?.ToString(), out int idProducto))
            {
                MostrarAviso("Seleccione un producto del detalle para quitarlo.", "Validación");
                return;
            }

            _ventaActual.QuitarDetalle(idProducto);
            RefrescarDetalle();
        }

        // Vuelve a dibujar la tabla y el total a partir de la venta actual.
        private void RefrescarDetalle()
        {
            string cliente = cmbCliente.SelectedItem is Cliente c && c.IdCliente != 0
                ? c.Nombre
                : "Cliente general";
            string fecha = dtpFechaVenta.Value.ToShortDateString();

            dgvDetalleVenta.Rows.Clear();
            foreach (DetalleVenta detalle in _ventaActual.Detalles)
            {
                int fila = dgvDetalleVenta.Rows.Add(
                    cliente,
                    fecha,
                    detalle.NombreProducto,
                    detalle.Cantidad,
                    detalle.PrecioUnitario);
                dgvDetalleVenta.Rows[fila].Tag = detalle.IdProducto;
            }

            dgvDetalleVenta.ClearSelection();
            lblTotal.Text = $"Total: {_ventaActual.Total.ToString("C", CultureInfo.CurrentCulture)}";
        }

        // ---------------------------------------------------------------
        // Registrar / cancelar
        // ---------------------------------------------------------------
        private void btnRegistrarVenta_Click(object? sender, EventArgs e)
        {
            if (_ventaActual.Detalles.Count == 0)
            {
                MostrarAviso("Agregue al menos un producto al detalle antes de registrar la venta.", "Validación");
                return;
            }

            string nombreCliente = cmbCliente.SelectedItem is Cliente c && c.IdCliente != 0
                ? c.Nombre
                : "Cliente general";

            DialogResult respuesta = MessageBox.Show(
                $"¿Desea registrar la venta?\n\n" +
                $"Cliente: {nombreCliente}\n" +
                $"Productos distintos: {_ventaActual.Detalles.Count}\n" +
                $"Total: {_ventaActual.Total.ToString("C", CultureInfo.CurrentCulture)}",
                "Confirmar venta", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (respuesta != DialogResult.Yes)
            {
                return;
            }

            try
            {
                _ventaActual.IdCliente = cmbCliente.SelectedItem is Cliente cli && cli.IdCliente != 0
                    ? cli.IdCliente
                    : null;
                _ventaActual.FechaVenta = dtpFechaVenta.Value;

                decimal total = _ventaActual.Total;
                int idVenta = _baseDatosVenta.Registrar(_ventaActual);

                MessageBox.Show(
                    $"Venta registrada correctamente.\n\n" +
                    $"N.º de venta: {idVenta}\n" +
                    $"Cliente: {nombreCliente}\n" +
                    $"Total: {total.ToString("C", CultureInfo.CurrentCulture)}\n\n" +
                    "El inventario fue actualizado.",
                    "Ventas", MessageBoxButtons.OK, MessageBoxIcon.Information);

                ReiniciarVenta();
                CargarProductos(); // refresca las existencias
            }
            catch (InvalidOperationException ex)
            {
                // Lo lanza BaseDatosVenta cuando un producto no tiene existencias suficientes.
                MessageBox.Show(ex.Message, "No se pudo registrar la venta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                CargarProductos();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("registrar la venta", ex);
            }
        }

        private void btnCancelar_Click(object? sender, EventArgs e)
        {
            if (_ventaActual.Detalles.Count > 0)
            {
                DialogResult respuesta = MessageBox.Show(
                    "¿Desea cancelar la venta en curso? Se quitarán todos los productos del detalle.",
                    "Cancelar venta", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (respuesta != DialogResult.Yes)
                {
                    return;
                }
            }

            ReiniciarVenta();
            MessageBox.Show("La venta fue cancelada.", "Ventas", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Deja el formulario listo para una venta nueva.
        private void ReiniciarVenta()
        {
            _ventaActual = new Venta();
            cmbCliente.SelectedIndex = 0;
            dtpFechaVenta.Value = DateTime.Now;
            cmbProducto.SelectedIndex = -1;
            nudStockVenta.Value = nudStockVenta.Minimum;
            txtPrecioVenta.Clear();
            RefrescarDetalle();
        }

        // ---------------------------------------------------------------
        // Regreso al menú principal (con MessageBox)
        // ---------------------------------------------------------------
        private void btnRetroceder_Click(object? sender, EventArgs e)
        {
            // 1) Si hay una venta sin registrar, se pide confirmación.
            if (_ventaActual.Detalles.Count > 0)
            {
                DialogResult respuesta = MessageBox.Show(
                    "Hay una venta en curso sin registrar. Si regresa, se perderán los productos agregados.\n\n" +
                    "¿Desea regresar de todas formas?",
                    "Venta sin registrar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (respuesta != DialogResult.Yes)
                {
                    MessageBox.Show("Puede continuar con la venta en curso.",
                        "Ventas", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            // 2) Se cierra el formulario y se vuelve al menú.
            Funcion_de_Regreso_Boton.Regreso(this);

            // 3) Mensaje final.
            MessageBox.Show("Ha regresado al menú principal.",
                "Ventas", MessageBoxButtons.OK, MessageBoxIcon.Information);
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