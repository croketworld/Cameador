using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Emgu.CV;
using Emgu.CV.Structure;


namespace Shameador
{
    public class IconSplitterForm : Form
    {
        private Panel dropPanel;
        private Label instructionLabel;

        public IconSplitterForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.dropPanel = new Panel();
            this.instructionLabel = new Label();

            // Configurar panel de drop
            this.dropPanel.Dock = DockStyle.Fill;
            this.dropPanel.AllowDrop = true;
            this.dropPanel.BackColor = Color.FromArgb(240, 240, 240);
            this.dropPanel.DragEnter += DropPanel_DragEnter;
            this.dropPanel.DragDrop += DropPanel_DragDrop;
            this.dropPanel.Paint += DropPanel_Paint;

            // Configurar label
            this.instructionLabel.Text = "Arrastra una imagen aquí para separar los iconos";
            this.instructionLabel.AutoSize = false;
            this.instructionLabel.Size = new Size(300, 50);
            this.instructionLabel.Location = new Point(
                (this.dropPanel.Width - 300) / 2,
                (this.dropPanel.Height - 50) / 2
            );
            this.instructionLabel.TextAlign = ContentAlignment.MiddleCenter;

            this.dropPanel.Controls.Add(this.instructionLabel);
            this.Controls.Add(this.dropPanel);

            this.Text = "Separador de Iconos";
            this.Size = new Size(800, 600);
        }

        private void DropPanel_Paint(object sender, PaintEventArgs e)
        {
            // Dibujar borde punteado
            using (var pen = new Pen(Color.Gray, 2) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
            {
                e.Graphics.DrawRectangle(pen, 10, 10, dropPanel.Width - 21, dropPanel.Height - 21);
            }
        }

        private void DropPanel_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Length > 0 && IsImageFile(files[0]))
                {
                    e.Effect = DragDropEffects.Copy;
                    dropPanel.BackColor = Color.FromArgb(200, 230, 255);
                    return;
                }
            }
            e.Effect = DragDropEffects.None;
            dropPanel.BackColor = Color.FromArgb(240, 240, 240);
        }

        private void DropPanel_DragDrop(object sender, DragEventArgs e)
        {
            dropPanel.BackColor = Color.FromArgb(240, 240, 240);

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Length > 0 && IsImageFile(files[0]))
                {
                    ProcessImage(files[0]);
                }
            }
        }

        private bool IsImageFile(string path)
        {
            string ext = Path.GetExtension(path).ToLower();
            return ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp";
        }

        private void ProcessImage(string imagePath)
        {
            try
            {
                // Cargar imagen
                Mat img = CvInvoke.Imread(imagePath);
                if (img.IsEmpty)
                {
                    MessageBox.Show("No se pudo cargar la imagen", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                instructionLabel.Text = $"Procesando: {Path.GetFileName(imagePath)}...";
                Application.DoEvents();

                // Crear directorio de salida
                string outputDir = Path.Combine(
                    Path.GetDirectoryName(imagePath),
                    Path.GetFileNameWithoutExtension(imagePath) + "_icons"
                );
                Directory.CreateDirectory(outputDir);

                // Convertir a escala de grises
                Mat gray = new Mat();
                CvInvoke.CvtColor(img, gray, Emgu.CV.CvEnum.ColorConversion.Bgr2Gray);

                // Threshold
                Mat thresh = new Mat();
                CvInvoke.Threshold(gray, thresh, 200, 255, Emgu.CV.CvEnum.ThresholdType.BinaryInv);

                // Operaciones morfológicas
                Mat kernel = CvInvoke.GetStructuringElement(
                    Emgu.CV.CvEnum.ElementShape.Rect,
                    new Size(3, 3),
                    new Point(-1, -1)
                );

                Mat dilation = new Mat();
                Mat erosion = new Mat();
                CvInvoke.Dilate(thresh, dilation, kernel, new Point(-1, -1), 2,
                    Emgu.CV.CvEnum.BorderType.Default, new MCvScalar(0));
                CvInvoke.Erode(dilation, erosion, kernel, new Point(-1, -1), 1,
                    Emgu.CV.CvEnum.BorderType.Default, new MCvScalar(0));

                // Encontrar contornos
                VectorOfVectorOfPoint contours = new VectorOfVectorOfPoint();
                Mat hierarchy = new Mat();
                CvInvoke.FindContours(erosion, contours, hierarchy,
                    Emgu.CV.CvEnum.RetrType.External,
                    Emgu.CV.CvEnum.ChainApproxMethod.ChainApproxSimple);

                int count = 0;
                for (int i = 0; i < contours.Size; i++)
                {
                    double area = CvInvoke.ContourArea(contours[i], false);

                    if (area > 500) // Filtrar ruido
                    {
                        Rectangle rect = CvInvoke.BoundingRect(contours[i]);

                        // Recortar ROI
                        Mat roi = new Mat(img, rect);

                        // Guardar
                        string filename = Path.Combine(outputDir, $"icon_{count:D3}.png");
                        CvInvoke.Imwrite(filename, roi);
                        count++;
                    }
                }

                // Limpiar memoria
                img.Dispose();
                gray.Dispose();
                thresh.Dispose();
                kernel.Dispose();
                dilation.Dispose();
                erosion.Dispose();
                hierarchy.Dispose();

                instructionLabel.Text = $"¡Listo! {count} iconos extraídos";
                MessageBox.Show(
                    $"Se extrajeron {count} iconos\nDirectorio: {outputDir}",
                    "Proceso completado",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                // Abrir directorio
                if (count > 0)
                {
                    System.Diagnostics.Process.Start(outputDir);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                instructionLabel.Text = "Arrastra una imagen aquí para separar los iconos";
            }
        }
    }
}