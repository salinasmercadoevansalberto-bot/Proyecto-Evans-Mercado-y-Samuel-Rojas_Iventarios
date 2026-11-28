using Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios.Metodos;
using System;
using System.Windows.Forms;

namespace Proyecto_Evans_Mercado_y_Samuel_Rojas_Iventarios
{
    [System.ComponentModel.DesignerCategory("Form")]
    public partial class FrmClientes : Form
    {
        public FrmClientes()
        {
            InitializeComponent();
        }

        private void label7_Click(object sender, EventArgs e)
        {

        }

        private void label10_Click(object sender, EventArgs e)
        {

        }
        private void btnRetroceder_Click(object sender, EventArgs e)
        {
            Funcion_de_Regreso_Boton.Regreso(this);
        }

        private void txtNombre_TextChanged(object sender, EventArgs e)
        {
            ErrorProvider_Metodos.MostrarErrorNombre(errorProvider1, txtNombre);
        }

        private void FrmClientes_Load(object sender, EventArgs e)
        {

        }
    }
}
