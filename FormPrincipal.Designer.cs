namespace SistemaIntegralGraficacion
{
    partial class FormPrincipal
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            tabPrincipal = new TabControl();
            tabColores = new TabPage();
            tabImagenes2D = new TabPage();
            tabImagenes3D = new TabPage();
            tabCurvas = new TabPage();
            tabAnimacion = new TabPage();
            tabPrincipal.SuspendLayout();
            SuspendLayout();
            // 
            // tabPrincipal
            // 
            tabPrincipal.Controls.Add(tabColores);
            tabPrincipal.Controls.Add(tabImagenes2D);
            tabPrincipal.Controls.Add(tabImagenes3D);
            tabPrincipal.Controls.Add(tabCurvas);
            tabPrincipal.Controls.Add(tabAnimacion);
            tabPrincipal.Dock = DockStyle.Fill;
            tabPrincipal.Location = new Point(0, 0);
            tabPrincipal.Name = "tabPrincipal";
            tabPrincipal.SelectedIndex = 0;
            tabPrincipal.Size = new Size(800, 450);
            tabPrincipal.TabIndex = 0;
            // 
            // tabColores
            // 
            tabColores.Location = new Point(4, 24);
            tabColores.Name = "tabColores";
            tabColores.Padding = new Padding(3);
            tabColores.Size = new Size(792, 422);
            tabColores.TabIndex = 0;
            tabColores.Text = "Colores";
            tabColores.UseVisualStyleBackColor = true;
            tabColores.Click += tabColores_Click;
            // 
            // tabImagenes2D
            // 
            tabImagenes2D.Location = new Point(4, 24);
            tabImagenes2D.Name = "tabImagenes2D";
            tabImagenes2D.Padding = new Padding(3);
            tabImagenes2D.Size = new Size(792, 422);
            tabImagenes2D.TabIndex = 1;
            tabImagenes2D.Text = "Imágenes 2D";
            tabImagenes2D.UseVisualStyleBackColor = true;
            // 
            // tabImagenes3D
            // 
            tabImagenes3D.Location = new Point(4, 24);
            tabImagenes3D.Name = "tabImagenes3D";
            tabImagenes3D.Size = new Size(792, 422);
            tabImagenes3D.TabIndex = 2;
            tabImagenes3D.Text = "Imágenes 3D";
            tabImagenes3D.UseVisualStyleBackColor = true;
            // 
            // tabCurvas
            // 
            tabCurvas.Location = new Point(4, 24);
            tabCurvas.Name = "tabCurvas";
            tabCurvas.Size = new Size(792, 422);
            tabCurvas.TabIndex = 3;
            tabCurvas.Text = "Curvas";
            tabCurvas.UseVisualStyleBackColor = true;
            // 
            // tabAnimacion
            // 
            tabAnimacion.Location = new Point(4, 24);
            tabAnimacion.Name = "tabAnimacion";
            tabAnimacion.Size = new Size(792, 422);
            tabAnimacion.TabIndex = 4;
            tabAnimacion.Text = "Animación";
            tabAnimacion.UseVisualStyleBackColor = true;
            // 
            // FormPrincipal
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(tabPrincipal);
            Name = "FormPrincipal";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Sistema Integral de Graficación";
            WindowState = FormWindowState.Maximized;
            tabPrincipal.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private TabControl tabPrincipal;
        private TabPage tabColores;
        private TabPage tabImagenes2D;
        private TabPage tabImagenes3D;
        private TabPage tabCurvas;
        private TabPage tabAnimacion;
    }
}
