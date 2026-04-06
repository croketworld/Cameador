using Emgu.CV;
using Emgu.CV.Structure;
using Emgu.CV.Util;
using System.Drawing.Imaging;
using System.Linq;

namespace Shameador
{
    internal class IconSplitterForm : Form
    {
        private Panel dropPanel;
        private Label instructionLabel;

        public IconSplitterForm()
        {
            InitializeComponent();
            dropPanel = new Panel();
            instructionLabel = new Label();
        }

        private void InitializeComponent()
        {
            this.dropPanel = new Panel();
            this.instructionLabel = new Label();

            // Configurar panel de drop
            this.dropPanel.Dock = DockStyle.Fill;
            this.dropPanel.AllowDrop = true;
            this.dropPanel.BackColor = Color.FromArgb(240, 240, 240);
#pragma warning disable CS8622 // La nulabilidad de los tipos de referencia del tipo de parámetro no coincide con el delegado de destino (posiblemente debido a los atributos de nulabilidad).
            this.dropPanel.DragEnter += DropPanel_DragEnter;
            this.dropPanel.DragDrop += DropPanel_DragDrop;
            this.dropPanel.Paint += DropPanel_Paint;
#pragma warning restore CS8622 // La nulabilidad de los tipos de referencia del tipo de parámetro no coincide con el delegado de destino (posiblemente debido a los atributos de nulabilidad).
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

            if (e == null || e.Data == null) return;
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            object? edata = e.Data.GetData(DataFormats.FileDrop);
            if (edata == null) return;
            string[]? ffs = (string[]?)e.Data.GetData(DataFormats.FileDrop);
            string[]? files = FilteredImagesDroped(ffs);
            if(files ==null || files.Length<= 0)
            {
                e.Effect = DragDropEffects.None;
                dropPanel.BackColor = Color.FromArgb(240, 240, 240);
            }
            else {
                e.Effect = DragDropEffects.Copy;
                dropPanel.BackColor = Color.FromArgb(200, 230, 255);
            }           
        }

        private string[] FilteredImagesDroped(string[] files) { 
            List<string> images =
            [
                .. from string file in files
                                let esimagen = IsImageFile(file)
                                where esimagen
                                select file,
            ];
            return [.. images];
        }

        private void DropPanel_DragDrop(object sender, DragEventArgs e)
        {
            if(e == null || e.Data == null) return;
            dropPanel.BackColor = Color.FromArgb(240, 240, 240);

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[]? files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files?.Length > 0 && IsImageFile(files[0]))
                {
                    ProcessImage(files[0]);
                }
            }
        }

        private bool IsImageFile(string path)
        {
            try {
                var img = System.Drawing.Image.FromFile(path);
                return img != null && ImageFormatAccepted(img);
            }
            catch { }
            return false;
        }
        private bool ImageFormatAccepted(Image img) {
            ImageFormat[] aceptados = 
                [ImageFormat.Bmp,
                ImageFormat.Emf,
                ImageFormat.Exif,
                ImageFormat.Gif,
                ImageFormat.Heif,
                ImageFormat.Icon,
                ImageFormat.Jpeg,
                ImageFormat.MemoryBmp,
                ImageFormat.Png,
                ImageFormat.Tiff,
                ImageFormat.Webp,
                ImageFormat.Wmf
                ];
            return aceptados.Contains(img.RawFormat);
        }
        private void ProcessImage(string imagePath)
        {
            if (!System.IO.File.Exists(imagePath)) return;
            Mat img = CvInvoke.Imread(imagePath);
            if(img == null || img.IsEmpty) return;
            // Crear directorio de salida
            var directory = Path.GetDirectoryName(imagePath);

            string outputDir = Path.Combine(directory,
                    Path.GetFileNameWithoutExtension(imagePath) + "_icons"
                );
                Directory.CreateDirectory(outputDir);

                // Convertir a escala de grises
                var gray = new Mat();
                CvInvoke.CvtColor(img, gray, Emgu.CV.CvEnum.ColorConversion.Bgr2Gray);

                // Threshold
                var thresh = new Mat();
                CvInvoke.Threshold(gray, thresh, 200, 255, Emgu.CV.CvEnum.ThresholdType.BinaryInv);

                // Operaciones morfológicas
                Mat kernel = CvInvoke.GetStructuringElement(
                    Emgu.CV.CvEnum.MorphShapes.Rectangle,
                    new Size(3, 3),
                    new Point(-1, -1)
                );

                var dilation = new Mat();
                var erosion = new Mat();
                CvInvoke.Dilate(thresh, dilation, kernel, new Point(-1, -1), 2,
                    Emgu.CV.CvEnum.BorderType.Default, new MCvScalar(0));
                CvInvoke.Erode(dilation, erosion, kernel, new Point(-1, -1), 1,
                    Emgu.CV.CvEnum.BorderType.Default, new MCvScalar(0));

                // Encontrar contornos
                VectorOfVectorOfPoint contours = new();
                var hierarchy = new Mat();
                CvInvoke.FindContours(erosion, contours, hierarchy,
                    Emgu.CV.CvEnum.RetrType.External,
                    Emgu.CV.CvEnum.ChainApproxMethod.ChainApproxSimple);

                int count = 0;
                for (int i = 0; i < contours.Size; i++)
                {
                    double area = CvInvoke.ContourArea(contours[i], false);

                    if (area > 500) // Filtrar ruido
                    {
                        Rectangle rect = CvInvoke.BoundingRectangle(contours[i]);

                        // Recortar ROI
                        var roi = new Mat(img, rect);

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
    }
}