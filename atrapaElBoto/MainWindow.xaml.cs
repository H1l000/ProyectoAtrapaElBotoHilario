using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace atrapaElBoto
{
    public partial class MainWindow : Window
    {
        private int duracioSegons = 30; // Duració de la partida en segons
        private int punts = 0;
        private int tempsRestant;
        private DispatcherTimer timer;
        private Button botoObjectiu;
        private Random rnd = new Random();

        // Ruta del JSON de puntuació (será C:\Users\{tuUsuario}\AppData\Local\atrapaElBoto)
        private string rutaPuntuacio;

        public MainWindow()
        {
            InitializeComponent();

            // Inicialitze el timer
            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += Timer_Tick;

            // Obtenc la ruta de la carpeta local del meu usuari (AppData\Local)
            var carpeta = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            // Cree una carpeta anomenada "atrapaElBoto" dins d'eixa ruta
            var carpetaApp = System.IO.Path.Combine(carpeta, "atrapaElBoto");

            // Si eixa carpeta encara no existix, la cree jo
            if (!Directory.Exists(carpetaApp)) Directory.CreateDirectory(carpetaApp);

            // Guarde la ruta completa de l'arxiu JSON on vull guardar la puntuació
            rutaPuntuacio = System.IO.Path.Combine(carpetaApp, "puntuacion.json");

            // Carregue la millor puntuació existent
            int millor = LlegirMillorPuntuacio();
            txtMillor.Text = millor.ToString();

            // Cree el botó objectiu (però no l'agregue encara)
            botoObjectiu = new Button
            {
                Width = 60,
                Height = 40,
                Content = "Atrapa",
            };
            botoObjectiu.Click += BotoObjectiu_Click;

            // Assegure que tenim mida del canvas al carregar la finestra
            this.Loaded += MainWindow_Loaded;
            canvasJoc.SizeChanged += PlayCanvas_SizeChanged;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
        }

        private void PlayCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            AjustarBotoDinsCanvas();
        }

        private void btnComençar_Click(object sender, RoutedEventArgs e)
        {
            ComençarPartida();
        }

        private void btnAtura_Click(object sender, RoutedEventArgs e)
        {
            AcabarPartida(false);
        }

        private void ComençarPartida()
        {
            punts = 0;
            txtPunts.Text = punts.ToString();

            tempsRestant = duracioSegons;
            txtTemps.Text = tempsRestant.ToString();

            if (!canvasJoc.Children.Contains(botoObjectiu))
            {
                canvasJoc.Children.Add(botoObjectiu);
            }

            PosicionarBotoAleatori();
            timer.Start();

            btnComençar.IsEnabled = false;
            btnAtura.IsEnabled = true;
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            tempsRestant--;
            txtTemps.Text = tempsRestant.ToString();

            if (tempsRestant <= 0)
            {
                AcabarPartida(true);
            }
        }

        private void AcabarPartida(bool porTiempo)
        {
            timer.Stop();
            btnComençar.IsEnabled = true;
            btnAtura.IsEnabled = false;

            if (canvasJoc.Children.Contains(botoObjectiu))
                canvasJoc.Children.Remove(botoObjectiu);

            int millorAntic = LlegirMillorPuntuacio();
            if (punts > millorAntic)
            {
                GuardarMillorPuntuacio(punts);
                txtMillor.Text = punts.ToString();
                MessageBox.Show($"Temps acabat! Has obtingut {punts} punts. Nova millor puntuació!", "Fi de la partida");
            }
            else
            {
                MessageBox.Show($"Temps acabat! Has obtingut {punts} punts.", "Fi de la partida");
            }
        }

        private void BotoObjectiu_Click(object sender, RoutedEventArgs e)
        {
            punts++;
            txtPunts.Text = punts.ToString();

            // De la tasca Opcional: Reproduir so al fer clic
            ReproducirSonido();

            // De la tasca Opcional: reduir mida del botonet per a dificultat progressiva
            if (botoObjectiu.Width > 30)
            {
                botoObjectiu.Width -= 2;
                botoObjectiu.Height -= 1;
            }

            PosicionarBotoAleatori();
        }

        private void PosicionarBotoAleatori()
        {
            double ancho = canvasJoc.ActualWidth;
            double alto = canvasJoc.ActualHeight;

            if (ancho <= 0 || alto <= 0)
            {
                canvasJoc.UpdateLayout();
                ancho = canvasJoc.ActualWidth;
                alto = canvasJoc.ActualHeight;
            }

            double maxLeft = Math.Max(0, ancho - botoObjectiu.Width);
            double maxTop = Math.Max(0, alto - botoObjectiu.Height);

            double left = rnd.NextDouble() * maxLeft;
            double top = rnd.NextDouble() * maxTop;

            Canvas.SetLeft(botoObjectiu, left);
            Canvas.SetTop(botoObjectiu, top);
        }

        private void AjustarBotoDinsCanvas()
        {
            if (!canvasJoc.Children.Contains(botoObjectiu)) return;

            double left = Canvas.GetLeft(botoObjectiu);
            double top = Canvas.GetTop(botoObjectiu);

            double ancho = canvasJoc.ActualWidth;
            double alto = canvasJoc.ActualHeight;

            if (left + botoObjectiu.Width > ancho)
            {
                left = Math.Max(0, ancho - botoObjectiu.Width);
                Canvas.SetLeft(botoObjectiu, left);
            }
            if (top + botoObjectiu.Height > alto)
            {
                top = Math.Max(0, alto - botoObjectiu.Height);
                Canvas.SetTop(botoObjectiu, top);
            }
        }

        // Mètode del so
        private void ReproducirSonido()
        {
            try
            {
                System.Media.SystemSounds.Beep.Play();
            }
            catch (Exception ex)
            {
            }
        }

        // Gestió del JSON de puntuació
        private int LlegirMillorPuntuacio()
        {
            try
            {
                if (File.Exists(rutaPuntuacio))
                {
                    string json = File.ReadAllText(rutaPuntuacio);
                    var doc = JsonSerializer.Deserialize<Puntuacio>(json);
                    if (doc != null) return doc.mejorPuntuacion;
                }
            }
            catch { }
            return 0;
        }

        private void GuardarMillorPuntuacio(int millor)
        {
            try
            {
                var doc = new Puntuacio { mejorPuntuacion = millor };
                var json = JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(rutaPuntuacio, json);
            }
            catch { }
        }

        private class Puntuacio
        {
            public int mejorPuntuacion { get; set; }
        }
    }
}
