namespace SistemaIntegralGraficacion.Modulos
{
    partial class ModuloCurvas
    {
        /// <summary> 
        /// Variable del diseñador necesaria.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Limpiar los recursos que se estén usando.
        /// </summary>
        /// <param name="disposing">true si los recursos administrados se deben desechar; false en caso contrario.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Código generado por el Diseñador de componentes

        /// <summary> 
        /// Método necesario para admitir el Diseñador. No se puede modificar
        /// el contenido de este método con el editor de código.
        /// </summary>
        private void InitializeComponent()
        {
            cmbCurva = new ComboBox();
            btnLimpiar = new Button();
            lblInfo = new Label();
            picLienzo = new PictureBox();
            ((System.ComponentModel.ISupportInitialize)picLienzo).BeginInit();
            SuspendLayout();
            // 
            // cmbCurva
            // 
            cmbCurva.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCurva.FormattingEnabled = true;
            cmbCurva.Location = new Point(47, 59);
            cmbCurva.Name = "cmbCurva";
            cmbCurva.Size = new Size(234, 23);
            cmbCurva.TabIndex = 0;
            cmbCurva.SelectedIndexChanged += cmbCurva_SelectedIndexChanged;
            // 
            // btnLimpiar
            // 
            btnLimpiar.Location = new Point(338, 47);
            btnLimpiar.Name = "btnLimpiar";
            btnLimpiar.Size = new Size(78, 45);
            btnLimpiar.TabIndex = 1;
            btnLimpiar.Text = "Limpiar";
            btnLimpiar.UseVisualStyleBackColor = true;
            btnLimpiar.Click += btnLimpiar_Click;
            // 
            // lblInfo
            // 
            lblInfo.AutoSize = true;
            lblInfo.Location = new Point(47, 29);
            lblInfo.Name = "lblInfo";
            lblInfo.Size = new Size(0, 15);
            lblInfo.TabIndex = 2;
            lblInfo.Click += lblInfo_Click;
            // 
            // picLienzo
            // 
            picLienzo.Dock = DockStyle.Fill;
            picLienzo.Location = new Point(0, 0);
            picLienzo.Name = "picLienzo";
            picLienzo.Size = new Size(1230, 810);
            picLienzo.TabIndex = 3;
            picLienzo.TabStop = false;
            picLienzo.Click += picLienzo_Click;
            // 
            // ModuloCurvas
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(lblInfo);
            Controls.Add(btnLimpiar);
            Controls.Add(cmbCurva);
            Controls.Add(picLienzo);
            Name = "ModuloCurvas";
            Size = new Size(1230, 810);
            ((System.ComponentModel.ISupportInitialize)picLienzo).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private ComboBox cmbCurva;
        private Button btnLimpiar;
        private Label lblInfo;
        private PictureBox picLienzo;
    }
}
