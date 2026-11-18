namespace SistemaIntegralGraficacion.Modulos
{
    partial class ModuloColores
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
            cmbModelo = new ComboBox();
            txtV1 = new TextBox();
            txtV2 = new TextBox();
            txtV3 = new TextBox();
            txtHex = new TextBox();
            btnConvertir = new Button();
            pnlMuestra = new Panel();
            lblHexResultado = new Label();
            dgvEquivalencias = new DataGridView();
            ((System.ComponentModel.ISupportInitialize)dgvEquivalencias).BeginInit();
            SuspendLayout();
            // 
            // cmbModelo
            // 
            cmbModelo.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbModelo.FormattingEnabled = true;
            cmbModelo.Location = new Point(554, 82);
            cmbModelo.Name = "cmbModelo";
            cmbModelo.Size = new Size(121, 23);
            cmbModelo.TabIndex = 0;
            // 
            // txtV1
            // 
            txtV1.Location = new Point(39, 82);
            txtV1.Name = "txtV1";
            txtV1.Size = new Size(100, 23);
            txtV1.TabIndex = 1;
            // 
            // txtV2
            // 
            txtV2.Location = new Point(170, 82);
            txtV2.Name = "txtV2";
            txtV2.Size = new Size(100, 23);
            txtV2.TabIndex = 2;
            // 
            // txtV3
            // 
            txtV3.Location = new Point(298, 82);
            txtV3.Name = "txtV3";
            txtV3.Size = new Size(100, 23);
            txtV3.TabIndex = 3;
            // 
            // txtHex
            // 
            txtHex.Location = new Point(39, 136);
            txtHex.Name = "txtHex";
            txtHex.Size = new Size(100, 23);
            txtHex.TabIndex = 4;
            // 
            // btnConvertir
            // 
            btnConvertir.Location = new Point(54, 203);
            btnConvertir.Name = "btnConvertir";
            btnConvertir.Size = new Size(75, 23);
            btnConvertir.TabIndex = 5;
            btnConvertir.Text = "Convertir";
            btnConvertir.UseVisualStyleBackColor = true;
            btnConvertir.Click += btnConvertir_Click;
            // 
            // pnlMuestra
            // 
            pnlMuestra.BorderStyle = BorderStyle.FixedSingle;
            pnlMuestra.Location = new Point(190, 178);
            pnlMuestra.Name = "pnlMuestra";
            pnlMuestra.Size = new Size(100, 100);
            pnlMuestra.TabIndex = 6;
            // 
            // lblHexResultado
            // 
            lblHexResultado.AutoSize = true;
            lblHexResultado.Font = new Font("Segoe UI", 15F);
            lblHexResultado.Location = new Point(39, 41);
            lblHexResultado.Name = "lblHexResultado";
            lblHexResultado.Size = new Size(52, 28);
            lblHexResultado.TabIndex = 7;
            lblHexResultado.Text = "HEX:";
            // 
            // dgvEquivalencias
            // 
            dgvEquivalencias.AllowUserToAddRows = false;
            dgvEquivalencias.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvEquivalencias.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvEquivalencias.Location = new Point(589, 269);
            dgvEquivalencias.Name = "dgvEquivalencias";
            dgvEquivalencias.ReadOnly = true;
            dgvEquivalencias.Size = new Size(240, 281);
            dgvEquivalencias.TabIndex = 8;
            // 
            // ModuloColores
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(dgvEquivalencias);
            Controls.Add(lblHexResultado);
            Controls.Add(pnlMuestra);
            Controls.Add(btnConvertir);
            Controls.Add(txtHex);
            Controls.Add(txtV3);
            Controls.Add(txtV2);
            Controls.Add(txtV1);
            Controls.Add(cmbModelo);
            Name = "ModuloColores";
            Size = new Size(1606, 983);
            Load += ModuloColores_Load;
            ((System.ComponentModel.ISupportInitialize)dgvEquivalencias).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private ComboBox cmbModelo;
        private TextBox txtV1;
        private TextBox txtV2;
        private TextBox txtV3;
        private TextBox txtHex;
        private Button btnConvertir;
        private Panel pnlMuestra;
        private Label lblHexResultado;
        private DataGridView dgvEquivalencias;
    }
}
