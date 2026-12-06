Sistema de Inventario y Ventas para Pulperías

Aplicación de escritorio que sirve como registro de inventario para negocios, pensada para pulperías y pequeños comercios. Permite llevar el control de productos, clientes, proveedores, compras y ventas desde una sola aplicación.

Dueños
Samuel Rojas
Evans Alberto

Función

Servir como registro de inventario para negocios: saber qué productos hay, cuántas unidades quedan, a quién se le compra y a quién se le vende.

Módulos
Módulo	Qué permite hacer
Categorías	Agrupar los productos (abarrotes, bebidas, limpieza, etc.).
Productos	Registrar código, nombre, categoría, precio de costo, precio de venta y existencias.
Clientes	Guardar nombre, cédula, teléfono, correo y dirección.
Proveedores	Guardar los datos de contacto de quienes surten el negocio.
Compras	Registrar compras a un proveedor con varios productos. Aumenta las existencias.
Ventas	Registrar ventas a un cliente con varios productos. Descuenta las existencias.

Cada formulario incluye botones para guardar, modificar, eliminar y limpiar, además de un buscador en los listados.

Tecnologías
C# con Windows Forms
.NET 10 (net10.0-windows)
SQL Server
Estructura del proyecto
├── BASE_DE_DATOS/
│   ├── 01_CrearBaseDatos.sql     Crea la base de datos SistemaInventarioVentas
│   ├── 02_CrearTablas.sql        Crea las 8 tablas
│   ├── 03_DatosPrueba.sql        Datos de ejemplo
│   └── Diagrama base de Datos.png
├── Clases/                       Clases del modelo (una por tabla)
├── Forms/                        Formularios de la aplicación
├── Funciones generales del fronted/
│   ├── ErrorProvider_Metodos.cs  Validaciones de campos
│   └── Funcion_de_Regreso_Boton.cs
└── Program.cs                    Punto de entrada (abre MenuPrincipal)
Base de datos

Tablas: Categorias, Productos, Clientes, Proveedores, Compras, DetalleCompra, Ventas y DetalleVenta.

Reglas principales:

Los códigos de producto son únicos.
Los precios y las existencias no pueden ser negativos.
Las cantidades de compras y ventas deben ser mayores que cero.
Una venta puede registrarse sin cliente asociado.

El diagrama completo está en BASE_DE_DATOS/Diagrama base de Datos.png.

Cómo ejecutarlo
Instalar Visual Studio con la carga de trabajo de escritorio de .NET y tener SQL Server disponible.
Abrir SQL Server Management Studio y ejecutar, en este orden:
BASE_DE_DATOS/01_CrearBaseDatos.sql
BASE_DE_DATOS/02_CrearTablas.sql
BASE_DE_DATOS/03_DatosPrueba.sql (opcional, para tener datos de ejemplo)
Revisar la cadena de conexión del proyecto y ajustarla al nombre de tu servidor SQL Server.
Abrir la solución (.slnx) en Visual Studio y presionar F5.
Uso básico
Desde el menú principal, crear las categorías y luego los productos.
Registrar proveedores y clientes.
Registrar una compra para ingresar mercadería al inventario.
Registrar una venta para descontar productos del inventario.
Curso

Proyecto de Programación II (ISB-13), UISIL.
