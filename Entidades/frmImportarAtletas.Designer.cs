namespace NatSys.UI
{
    partial class frmImportarAtletas
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblInstrucciones = new System.Windows.Forms.Label();
            this.btnDescargarPlantilla = new System.Windows.Forms.Button();
            this.btnImportar = new System.Windows.Forms.Button();
            this.lblResultado = new System.Windows.Forms.Label();
            this.lstErrores = new System.Windows.Forms.ListBox();
            this.btnCerrar = new System.Windows.Forms.Button();
            this.SuspendLayout();
            //
            // lblInstrucciones
            //
            this.lblInstrucciones.Location = new System.Drawing.Point(20, 15);
            this.lblInstrucciones.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.lblInstrucciones.Name = "lblInstrucciones";
            this.lblInstrucciones.Size = new System.Drawing.Size(560, 95);
            this.lblInstrucciones.TabIndex = 0;
            this.lblInstrucciones.Text = "1. Descargá la plantilla y completala con una fila por atleta. Nombre, apellido y fecha de nacimiento son obligatorios; categoría y pruebas, opcionales.\r\n"
                + "2. Elegí el archivo completado. Se cargan las filas correctas y las que tienen errores se listan abajo.\r\n"
                + "Si un atleta ya está cargado, se deja como está.";
            //
            // btnDescargarPlantilla
            //
            this.btnDescargarPlantilla.Location = new System.Drawing.Point(20, 115);
            this.btnDescargarPlantilla.Name = "btnDescargarPlantilla";
            this.btnDescargarPlantilla.Size = new System.Drawing.Size(180, 35);
            this.btnDescargarPlantilla.TabIndex = 1;
            this.btnDescargarPlantilla.Text = "Descargar plantilla";
            this.btnDescargarPlantilla.UseVisualStyleBackColor = true;
            this.btnDescargarPlantilla.Click += new System.EventHandler(this.btnDescargarPlantilla_Click);
            //
            // btnImportar
            //
            this.btnImportar.Location = new System.Drawing.Point(215, 115);
            this.btnImportar.Name = "btnImportar";
            this.btnImportar.Size = new System.Drawing.Size(200, 35);
            this.btnImportar.TabIndex = 2;
            this.btnImportar.Text = "Elegir archivo e importar";
            this.btnImportar.UseVisualStyleBackColor = true;
            this.btnImportar.Click += new System.EventHandler(this.btnImportar_Click);
            //
            // lblResultado
            //
            this.lblResultado.Location = new System.Drawing.Point(20, 165);
            this.lblResultado.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.lblResultado.Name = "lblResultado";
            this.lblResultado.Size = new System.Drawing.Size(560, 40);
            this.lblResultado.TabIndex = 3;
            this.lblResultado.Text = "";
            //
            // lstErrores
            //
            this.lstErrores.Location = new System.Drawing.Point(20, 210);
            this.lstErrores.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.lstErrores.HorizontalScrollbar = true;
            this.lstErrores.IntegralHeight = false;
            this.lstErrores.Name = "lstErrores";
            this.lstErrores.Size = new System.Drawing.Size(560, 170);
            this.lstErrores.TabIndex = 4;
            //
            // btnCerrar
            //
            this.btnCerrar.Location = new System.Drawing.Point(480, 395);
            this.btnCerrar.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right;
            this.btnCerrar.Name = "btnCerrar";
            this.btnCerrar.Size = new System.Drawing.Size(100, 35);
            this.btnCerrar.TabIndex = 5;
            this.btnCerrar.Text = "Cerrar";
            this.btnCerrar.UseVisualStyleBackColor = true;
            this.btnCerrar.Click += new System.EventHandler(this.btnCerrar_Click);
            //
            // frmImportarAtletas
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(600, 445);
            this.Controls.Add(this.btnCerrar);
            this.Controls.Add(this.lstErrores);
            this.Controls.Add(this.lblResultado);
            this.Controls.Add(this.btnImportar);
            this.Controls.Add(this.btnDescargarPlantilla);
            this.Controls.Add(this.lblInstrucciones);
            this.MinimizeBox = false;
            this.Name = "frmImportarAtletas";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "NAT-SYS - Importar atletas desde Excel";
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Label lblInstrucciones;
        private System.Windows.Forms.Button btnDescargarPlantilla;
        private System.Windows.Forms.Button btnImportar;
        private System.Windows.Forms.Label lblResultado;
        private System.Windows.Forms.ListBox lstErrores;
        private System.Windows.Forms.Button btnCerrar;
    }
}
