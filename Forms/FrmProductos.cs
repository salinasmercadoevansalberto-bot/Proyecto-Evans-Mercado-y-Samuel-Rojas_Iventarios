using Microsoft.Data.SqlClient;
using Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios.Clases;
using Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios.Metodos;
using System.Globalization;

namespace Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios
{
    [System.ComponentModel.DesignerCategory("Form")]
    public partial class FrmProductos : Form
    {
        private readonly BaseDatosProducto _baseDatosProducto = new BaseDatosProducto();
        private readonly BaseDatosCategoria _baseDatosCategoria = new BaseDatosCategoria();

        // Validaciones del formulario según los tamaños y restricciones de Productos.
        private bool ValidarDatos()
        {
            if (string.IsNullOrWhiteSpace(txtCodigo.Text))
            {
                MostrarValidacion("Ingrese el código del producto.", txtCodigo);
                return false;
            }

            if (txtCodigo.Text.Trim().Length > 30)
            {
                MostrarValidacion("El código no puede superar los 30 caracteres.", txtCodigo);
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                MostrarValidacion("Ingrese el nombre del producto.", txtNombre);
                return false;
            }

            if (txtNombre.Text.Trim().Length > 100)
            {
                MostrarValidacion("El nombre no puede superar los 100 caracteres.", txtNombre);
                return false;
            }

            if (cmbCategoria.SelectedValue == null || cmbCategoria.SelectedIndex < 0 ||
                !int.TryParse(cmbCategoria.SelectedValue.ToString(), out _))
            {
                MostrarValidacion("Seleccione una categoría.", cmbCategoria);
                return false;
            }

            if (!decimal.TryParse(txtPrecioCosto.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal precioCosto) || precioCosto < 0)
            {
                MostrarValidacion("Ingrese un precio de costo válido, mayor o igual que cero.", txtPrecioCosto);
                return false;
            }

            if (!decimal.TryParse(txtPrecioVenta.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal precioVenta) || precioVenta < 0)
            {
                MostrarValidacion("Ingrese un precio de venta válido, mayor o igual que cero.", txtPrecioVenta);
                return false;
            }

            if (!int.TryParse(txtExistencias.Text, out int existencias) || existencias < 0)
            {
                MostrarValidacion("Las existencias deben ser un número entero mayor o igual que cero.", txtExistencias);
                return false;
            }

            return true;
        }

        public FrmProductos()
        {
            InitializeComponent();
            txtCodigo.MaxLength = 30;
            txtNombre.MaxLength = 100;
            txtBuscar.MaxLength = 130;
        }

        // Carga categorías y productos al abrir el formulario.
        private void FrmProductos_Load(object sender, EventArgs e)
        {
            dgvProductos.ReadOnly = true;
            dgvProductos.AllowUserToAddRows = false;
            dgvProductos.AllowUserToDeleteRows = false;
            dgvProductos.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvProductos.MultiSelect = false;
            dgvProductos.AutoGenerateColumns = false;

            CargarCategorias();
            CargarProductos();
        }

        // Carga las categorías mostrando el nombre y guardando su ID SQL como valor.
        private void CargarCategorias()
        {
            try
            {
                cmbCategoria.DataSource = null;
                cmbCategoria.DisplayMember = nameof(Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios.Clases.Categoria.Nombre);
                cmbCategoria.ValueMember = nameof(Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios.Clases.Categoria.IdCategoria);
                cmbCategoria.DataSource = _baseDatosCategoria.Listar();
                cmbCategoria.SelectedIndex = -1;
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("cargar las categorías", ex);
            }
        }

        // Carga los productos activos o filtra por código y nombre.
        private void CargarProductos()
        {
            try
            {
                List<Producto> productos = string.IsNullOrWhiteSpace(txtBuscar.Text)
                    ? _baseDatosProducto.Listar(soloActivos: true)
                    : _baseDatosProducto.BuscarPorNombre(txtBuscar.Text.Trim(), soloActivos: true);

                dgvProductos.Rows.Clear();
                foreach (Producto producto in productos)
                {
                    int indiceFila = dgvProductos.Rows.Add(
                        producto.Codigo,
                        producto.Nombre,
                        producto.NombreCategoria ?? string.Empty,
                        producto.PrecioCosto,
                        producto.PrecioVenta,
                        producto.Existencias);
                    dgvProductos.Rows[indiceFila].Tag = producto.IdProducto;
                }

                dgvProductos.ClearSelection();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("cargar los productos", ex);
            }
        }

        // Registra un producto nuevo.
        private void btnGuardar_Click(object sender, EventArgs e)
        {
            if (!ValidarDatos())
            {
                return;
            }

            try
            {
                Producto producto = CrearProducto();
                _baseDatosProducto.Registrar(producto);
                MostrarProductoGuardado("Producto registrado correctamente", producto);
                LimpiarCampos();
                CargarProductos();
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                MostrarAviso("Ya existe un producto con ese código.", "Código duplicado");
                txtCodigo.Focus();
                txtCodigo.SelectAll();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("registrar el producto", ex);
            }
        }

        // Modifica el producto seleccionado en la tabla.
        private void btnModificar_Click(object sender, EventArgs e)
        {
            if (!ObtenerIdProductoSeleccionado(out int idProducto))
            {
                MostrarAviso("Seleccione un producto para modificar.", "Validación");
                return;
            }

            if (!ValidarDatos())
            {
                return;
            }

            try
            {
                Producto producto = CrearProducto();
                producto.IdProducto = idProducto;

                if (!_baseDatosProducto.Modificar(producto))
                {
                    MostrarAviso("El producto seleccionado ya no existe.", "Productos");
                    CargarProductos();
                    return;
                }

                MostrarProductoGuardado("Producto modificado correctamente", producto);
                LimpiarCampos();
                CargarProductos();
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                MostrarAviso("Ya existe otro producto con ese código.", "Código duplicado");
                txtCodigo.Focus();
                txtCodigo.SelectAll();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("modificar el producto", ex);
            }
        }

        // Desactiva el producto para conservar sus detalles históricos de compra y venta.
        private void btnEliminar_Click(object sender, EventArgs e)
        {
            if (!ObtenerIdProductoSeleccionado(out int idProducto))
            {
                MostrarAviso("Seleccione un producto para desactivar.", "Validación");
                return;
            }

            DialogResult respuesta = MessageBox.Show(
                "¿Desea desactivar el producto seleccionado?", "Confirmar desactivación",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (respuesta != DialogResult.Yes)
            {
                return;
            }

            try
            {
                if (!_baseDatosProducto.Desactivar(idProducto))
                {
                    MostrarAviso("El producto seleccionado ya no existe.", "Productos");
                    CargarProductos();
                    return;
                }

                MostrarAviso("Producto desactivado correctamente.", "Productos");
                LimpiarCampos();
                CargarProductos();
            }
            catch (Exception ex)
            {
                MostrarErrorOperacion("desactivar el producto", ex);
            }
        }

        // Crea el producto con el ID de categoría seleccionado.
        private Producto CrearProducto()
        {
            return new Producto
            {
                Codigo = txtCodigo.Text.Trim(),
                Nombre = txtNombre.Text.Trim(),
                IdCategoria = Convert.ToInt32(cmbCategoria.SelectedValue),
                PrecioCosto = decimal.Parse(txtPrecioCosto.Text, NumberStyles.Number, CultureInfo.CurrentCulture),
                PrecioVenta = decimal.Parse(txtPrecioVenta.Text, NumberStyles.Number, CultureInfo.CurrentCulture),
                Existencias = int.Parse(txtExistencias.Text),
                NombreCategoria = (cmbCategoria.SelectedItem as Categoria)?.Nombre
            };
        }

        // Copia a los campos los datos del producto seleccionado.
        private void dgvProductos_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }

            DataGridViewRow fila = dgvProductos.Rows[e.RowIndex];
            txtCodigo.Text = fila.Cells["Codigo"].Value?.ToString() ?? string.Empty;
            txtNombre.Text = fila.Cells["Nombre"].Value?.ToString() ?? string.Empty;
            string nombreCategoria = fila.Cells["Categoria"].Value?.ToString() ?? string.Empty;
            foreach (object elemento in cmbCategoria.Items)
            {
                if (elemento is Categoria categoria && categoria.Nombre == nombreCategoria)
                {
                    cmbCategoria.SelectedValue = categoria.IdCategoria;
                    break;
                }
            }
            txtPrecioCosto.Text = Convert.ToDecimal(fila.Cells["PrecioCosto"].Value)
                .ToString(CultureInfo.CurrentCulture);
            txtPrecioVenta.Text = Convert.ToDecimal(fila.Cells["PrecioVenta"].Value)
                .ToString(CultureInfo.CurrentCulture);
            txtExistencias.Text = fila.Cells["Existencias"].Value?.ToString() ?? string.Empty;
        }

        // Filtra por nombre o código mientras se escribe.
        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            CargarProductos();
        }

        // Limpia los campos y la selección actual.
        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            LimpiarCampos();
            CargarProductos();
        }

        private void LimpiarCampos()
        {
            txtCodigo.Clear();
            txtNombre.Clear();
            txtPrecioCosto.Clear();
            txtPrecioVenta.Clear();
            txtExistencias.Clear();
            cmbCategoria.SelectedIndex = -1;
            dgvProductos.ClearSelection();
            txtCodigo.Focus();
        }

        private bool ObtenerIdProductoSeleccionado(out int idProducto)
        {
            idProducto = 0;
            if (dgvProductos.CurrentRow == null || dgvProductos.CurrentRow.IsNewRow)
            {
                return false;
            }

            object? valor = dgvProductos.CurrentRow.Tag;
            return valor != null && int.TryParse(valor.ToString(), out idProducto);
        }

        // Regresa al formulario anterior.
        private void button1_Click(object sender, EventArgs e)
        {
            Funcion_de_Regreso_Boton.Regreso(this);
        }

        // Muestra el motivo de una validación y enfoca el control que debe corregirse.
        private static void MostrarValidacion(string mensaje, Control control)
        {
            MessageBox.Show(mensaje, "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            control.Focus();
        }

        // Muestra un aviso relacionado con una acción del formulario.
        private static void MostrarAviso(string mensaje, string titulo)
        {
            MessageBox.Show(mensaje, titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // Muestra el error ocurrido durante una operación.
        private static void MostrarErrorOperacion(string operacion, Exception excepcion)
        {
            MessageBox.Show($"No se pudo {operacion}: {excepcion.Message}",
                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // Muestra los datos principales del producto registrado o modificado.
        private static void MostrarProductoGuardado(string mensaje, Producto producto)
        {
            string detalle = $"{mensaje}.\n\n" +
                $"Código: {producto.Codigo}\n" +
                $"Nombre: {producto.Nombre}\n" +
                $"Categoría: {producto.NombreCategoria ?? "Sin categoría"}\n" +
                $"Precio de costo: {producto.PrecioCosto.ToString("C", CultureInfo.CurrentCulture)}\n" +
                $"Precio de venta: {producto.PrecioVenta.ToString("C", CultureInfo.CurrentCulture)}\n" +
                $"Existencias: {producto.Existencias}";

            MessageBox.Show(detalle, "Productos", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
