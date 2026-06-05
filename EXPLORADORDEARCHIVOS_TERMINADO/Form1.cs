using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using EXPLORADORDEARCHIVOS_TERMINADO.Processing;
using EXPLORADORDEARCHIVOS_TERMINADO.Services;

namespace EXPLORADORDEARCHIVOS_TERMINADO
{
    public partial class Form1 : Form
    {
        private string _currentPath;
        private Stack<string> _history = new Stack<string>();

        int idxVideo, idxMusic, idxText, idxFolder, idxOther, idxImage;

        private Dictionary<string, string> _shortcutPaths = new Dictionary<string, string>();

        // Servicios multimedia (inyectados en los formularios)
        private readonly AudioService _audioService = new AudioService();

        // Instancias de los formularios
        private FormMP3 _formMP3;
        private FormMP4 _formMP4;
        private FormDataBase _formDataBase;
        private FormCorrector _formCorrector;
        private FormEdit _formEdit;
        private FormGrabadora _formGrabadora;
        private FormEditarFotos _formEditarFotos;
        private Point _dragStartPoint;
        public Form1()
        {
            InitializeComponent();

            imageList1.ImageSize = new Size(24, 24);
            LoadCustomIcons();
            ConfigurarGrid1();
            ConfigurarGrid2();

            string userDocs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            LoadDirectory(userDocs);

            InitializeQuickAccess();
            // Eventos
            dataGridView1.ContextMenuStrip = contextMenuDataGrid;
            dataGridView1.CellDoubleClick += dataGridView1_CellDoubleClick;
            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged;
            btnOpen.Click += btnOpen_Click;
            btnBack.Click += btnBack_Click;
            btnDrives.Click += btnDrives_Click;
            txtPath.KeyDown += txtPath_KeyDown;
            listBoxShortcuts.DoubleClick += ListBoxShortcuts_DoubleClick;
            mnuNewFolder.Click += mnuNewFolder_Click;
            mnuRename.Click += mnuRename_Click;
            mnuDelete.Click += mnuDelete_Click;
            dataGridView1.CellMouseDown += dataGridView1_CellMouseDown;
            dataGridView1.CellMouseMove += dataGridView1_CellMouseMove;
            dataGridView1.DragEnter += dataGridView1_DragEnter;
            dataGridView1.DragDrop += dataGridView1_DragDrop;

            this.FormClosing += (s, e) =>
            {
                if (_formMP3 != null && !_formMP3.IsDisposed)
                {
                    _formMP3.CerrarCompletamente();
                    _formMP3.Close();
                }
                if (_formMP4 != null && !_formMP4.IsDisposed)
                {
                    _formMP4.Close();
                }
            };
        }

        // ================= ACCESO RÁPIDO ==================
        private void InitializeQuickAccess()
        {
            listBoxShortcuts.Items.Clear();
            _shortcutPaths.Clear();

            // Documentos
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (Directory.Exists(docs))
            {
                _shortcutPaths.Add("Documentos", docs);
                listBoxShortcuts.Items.Add("Documentos");
            }

            // Descargas
            string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (Directory.Exists(downloads))
            {
                _shortcutPaths.Add("Descargas", downloads);
                listBoxShortcuts.Items.Add("Descargas");
            }

            // Imágenes
            string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (Directory.Exists(pictures))
            {
                _shortcutPaths.Add("Imágenes", pictures);
                listBoxShortcuts.Items.Add("Imágenes");
            }

            // Música
            string music = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
            if (Directory.Exists(music))
            {
                _shortcutPaths.Add("Música", music);
                listBoxShortcuts.Items.Add("Música");
            }

            // Vídeos
            string videos = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
            if (Directory.Exists(videos))
            {
                _shortcutPaths.Add("Vídeos", videos);
                listBoxShortcuts.Items.Add("Vídeos");
            }

            // Escritorio
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            if (Directory.Exists(desktop))
            {
                _shortcutPaths.Add("Escritorio", desktop);
                listBoxShortcuts.Items.Add("Escritorio");
            }

            // Este equipo
            _shortcutPaths.Add("Este equipo", "DRIVES");
            listBoxShortcuts.Items.Add("Este equipo");
        }

        private void ListBoxShortcuts_DoubleClick(object sender, EventArgs e)
        {
            if (listBoxShortcuts.SelectedIndex < 0) return;

            string selectedItem = listBoxShortcuts.SelectedItem.ToString().Trim();

            // Buscar la clave sin emoji en el diccionario
            string clave = null;
            foreach (var key in _shortcutPaths.Keys)
            {
                if (selectedItem.EndsWith(key))
                {
                    clave = key;
                    break;
                }
            }

            if (clave != null && _shortcutPaths.TryGetValue(clave, out string path))
            {
                if (path == "DRIVES")
                    btnDrives_Click(null, null);
                else
                    LoadDirectory(path);
            }
        }

        // ================= ICONOS ==================
        private void LoadCustomIcons()
        {
            imageList1.Images.Clear();

            imageList1.Images.Add(Properties.Resources.VideoIcon);      // Índice 0
            idxVideo = 0;

            imageList1.Images.Add(Properties.Resources.MusicIcon);      // Índice 1
            idxMusic = 1;

            imageList1.Images.Add(Properties.Resources.DocumentIcon);   // Índice 2
            idxText = 2;

            imageList1.Images.Add(Properties.Resources.FolderIcon);     // Índice 3
            idxFolder = 3;

            imageList1.Images.Add(Properties.Resources.IncognitIcon);   // Índice 4
            idxOther = 4;

            imageList1.Images.Add(Properties.Resources.CameraIcon);     // Índice 5
            idxImage = 5;
        }


        // ================= CONFIG GRID ==================
        private void ConfigurarGrid1()
        {
            dataGridView1.Columns.Clear();

            DataGridViewImageColumn colIcon = new DataGridViewImageColumn();
            colIcon.Name = "Icono";
            colIcon.Width = 30;
            dataGridView1.Columns.Add(colIcon);

            dataGridView1.Columns.Add("Nombre", "Nombre");
            dataGridView1.Columns.Add("Tipo", "Tipo");
            dataGridView1.Columns.Add("Contenido", "Contenido");
            dataGridView1.Columns.Add("Tamano", "Tamaño");
            dataGridView1.Columns.Add("Fecha", "Fecha");

            DataGridViewTextBoxColumn colPath = new DataGridViewTextBoxColumn();
            colPath.Name = "Ruta";
            colPath.Visible = false;
            dataGridView1.Columns.Add(colPath);
        }

        private void ConfigurarGrid2()
        {
            dataGridView2.Columns.Clear();
            dataGridView2.ReadOnly = true;
            dataGridView2.AllowUserToAddRows = false;
            dataGridView2.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            DataGridViewImageColumn colIcon = new DataGridViewImageColumn();
            colIcon.Name = "Icono";
            colIcon.Width = 30;
            dataGridView2.Columns.Add(colIcon);

            dataGridView2.Columns.Add("Nombre", "Nombre");
            dataGridView2.Columns.Add("Contenido", "Contenido");

            foreach (DataGridViewColumn col in dataGridView2.Columns)
                col.ReadOnly = true;
        }

        // ================= LOAD DIRECTORY ==================
        private void LoadDirectory(string path)
        {
            try
            {
                dataGridView1.Rows.Clear();
                txtPath.Text = path;
                _currentPath = path;

                DirectoryInfo dirInfo = new DirectoryInfo(path);

                foreach (var d in dirInfo.GetDirectories())
                {
                    int subFolders = 0;
                    int subFiles = 0;
                    try
                    {
                        subFolders = Directory.GetDirectories(d.FullName).Length;
                        subFiles = Directory.GetFiles(d.FullName).Length;
                    }
                    catch { }

                    dataGridView1.Rows.Add(
                        GetIcon(true, d.FullName),
                        d.Name,
                        "Carpeta",
                        $"{subFolders} carpetas, {subFiles} archivos",
                        "",
                        d.LastWriteTime,
                        d.FullName
                    );
                }
                foreach (var f in dirInfo.GetFiles())
                {
                    dataGridView1.Rows.Add(
                        GetIcon(false, f.FullName),
                        f.Name,
                        f.Extension,
                        "-",
                        FileSizeFormatter.Format(f.Length),
                        f.LastWriteTime,
                        f.FullName
                    );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar carpeta: " + ex.Message);
            }
        }

        // ================= ICON BY TYPE ==================
        private Image GetIcon(bool isDirectory, string path)
        {
            if (isDirectory && idxFolder >= 0)
                return imageList1.Images[idxFolder];

            string ext = Path.GetExtension(path).ToLower().TrimStart('.');

            // Imágenes: jpg, jpeg, png, gif ? CameraIcon
            if (FileTypeClassifier.IsImage(ext) && idxImage >= 0)
                return imageList1.Images[idxImage];

            // Vídeos: mp4, avi, mkv, mov ? VideoIcon
            if (FileTypeClassifier.IsVideo(ext) && idxVideo >= 0)
                return imageList1.Images[idxVideo];

            // Música: mp3, wav, aac ? MusicIcon
            if (FileTypeClassifier.IsMusic(ext) && idxMusic >= 0)
                return imageList1.Images[idxMusic];

            // Documentos: txt, csv, json, xml, log, pdf, word ? DocumentIcon
            if (FileTypeClassifier.IsText(ext) && idxText >= 0)
                return imageList1.Images[idxText];

            // Otros: cualquier otra extensión ? IncognitIcon
            if (idxOther >= 0)
                return imageList1.Images[idxOther];

            return null;
        }

       
        // ================= REPRODUCCIÓN AUTOMÁTICA ==================
        private void AbrirReproductor(string rutaArchivo)
        {
            string ext = Path.GetExtension(rutaArchivo).ToLower().TrimStart('.');

            if (FileTypeClassifier.IsVideo(ext))
            {
                // Abrir FormMP4
                if (_formMP4 == null || _formMP4.IsDisposed)
                {
                    _formMP4 = new FormMP4();
                    _formMP4.FormClosed += (s, e) => _formMP4 = null;
                    _formMP4.Show();
                }

                // Cargar y reproducir el video
                _formMP4.CargarYReproducir(rutaArchivo);
                _formMP4.BringToFront();
            }
            else if (FileTypeClassifier.IsMusic(ext))
            {
                // Abrir FormMP3
                if (_formMP3 == null || _formMP3.IsDisposed)
                {
                    _formMP3 = new FormMP3(_audioService);
                    _formMP3.FormClosed += (s, e) => _formMP3 = null;
                    _formMP3.Show();
                }

                // Agregar y reproducir la canción
                _formMP3.AgregarYReproducir(rutaArchivo);
                _formMP3.BringToFront();
            }
            else if (FileTypeClassifier.IsImage(ext))
            {
                // Abrir FormEditarFotos
                if (_formEditarFotos == null || _formEditarFotos.IsDisposed)
                {
                    _formEditarFotos = new FormEditarFotos();
                    _formEditarFotos.FormClosed += (s, e) => _formEditarFotos = null;
                    _formEditarFotos.Show();
                }

                // Cargar la imagen automáticamente
                _formEditarFotos.AbrirImagenDesdeRuta(rutaArchivo);
                _formEditarFotos.BringToFront();
            }
        }

        // ================= EVENTS ==================
        private void dataGridView1_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            string path = dataGridView1.Rows[e.RowIndex]
                .Cells["Ruta"].Value?.ToString();

            if (string.IsNullOrEmpty(path)) return;

            if (Directory.Exists(path))
            {
                if (!string.IsNullOrEmpty(_currentPath) && _currentPath != "DRIVES")
                    _history.Push(_currentPath);

                LoadDirectory(path);
            }
            else if (File.Exists(path))
            {
                string ext = Path.GetExtension(path).ToLower().TrimStart('.');

                // ? MODIFICADO: Agregar IsImage aquí también
                if (FileTypeClassifier.IsMusic(ext) || FileTypeClassifier.IsVideo(ext) || FileTypeClassifier.IsImage(ext))
                {
                    AbrirReproductor(path);
                }
                else
                {
                    // Si es otro tipo, abrir con programa predeterminado
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = path,
                        UseShellExecute = true
                    });
                }
            }
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow == null) return;

            string path = dataGridView1.CurrentRow.Cells["Ruta"].Value?.ToString();

            if (string.IsNullOrEmpty(path)) return;

            if (Directory.Exists(path))
                MostrarContenidoGrid2(path);
            else
                dataGridView2.Rows.Clear();

            // NUEVO: Agregar archivo de audio a la lista automáticamente al seleccionar
            if (File.Exists(path))
            {
                string ext = Path.GetExtension(path).ToLower().TrimStart('.');

                if (FileTypeClassifier.IsMusic(ext) && _formMP3 != null && !_formMP3.IsDisposed)
                {
                    // Si FormMP3 está abierto, agregar la canción a la playlist
                    _formMP3.AgregarALista(path);
                }
            }
        }
        private void dataGridView1_CellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0) return;

            // CLIC DERECHO: Selecciona y prepara menú contextual
            if (e.Button == MouseButtons.Right)
            {
                dataGridView1.ClearSelection();
                dataGridView1.Rows[e.RowIndex].Selected = true;
                if (e.ColumnIndex >= 0)
                {
                    dataGridView1.CurrentCell = dataGridView1.Rows[e.RowIndex].Cells[e.ColumnIndex];
                }
            }
            // CLIC IZQUIERDO: Guardamos la posición inicial por si quiere arrastrar
            else if (e.Button == MouseButtons.Left)
            {
                dataGridView1.ClearSelection();
                dataGridView1.Rows[e.RowIndex].Selected = true;

                // Guardamos las coordenadas del clic actual en la pantalla
                _dragStartPoint = dataGridView1.PointToClient(Cursor.Position);
            }
        }
        private void dataGridView1_CellMouseMove(object sender, DataGridViewCellMouseEventArgs e)
        {
            // Si no se está presionando el clic izquierdo, no nos interesa
            if (e.Button != MouseButtons.Left || e.RowIndex < 0) return;

            // Calcular cuánto se ha movido el mouse desde el punto inicial
            Point currentPoint = dataGridView1.PointToClient(Cursor.Position);
            int deltaX = Math.Abs(currentPoint.X - _dragStartPoint.X);
            int deltaY = Math.Abs(currentPoint.Y - _dragStartPoint.Y);

            // SystemInformation.DragSize define el tamaño mínimo (unos 4 píxeles) 
            // que se debe mover el mouse para que Windows lo considere un arrastre real
            if (deltaX > SystemInformation.DragSize.Width || deltaY > SystemInformation.DragSize.Height)
            {
                string rutaOrigen = dataGridView1.Rows[e.RowIndex].Cells["Ruta"].Value?.ToString() ?? "";

                if (!string.IsNullOrEmpty(rutaOrigen))
                {
                    // Ahora sí, iniciamos el arrastre de manera segura
                    dataGridView1.DoDragDrop(rutaOrigen, DragDropEffects.Move);
                }
            }
        }
        private void dataGridView1_DragEnter(object sender, DragEventArgs e)
        {
            // Forzamos a que acepte el efecto de mover sin importar el formato interno del string
            e.Effect = DragDropEffects.Move;
        }
        private void dataGridView1_DragDrop(object sender, DragEventArgs e)
        {
            try
            {
                // 1. Obtener la ruta del elemento arrastrado
                string rutaOrigen = (string)e.Data.GetData(DataFormats.Text);

                // Alerta de diagnóstico 1
                if (string.IsNullOrEmpty(rutaOrigen))
                {
                    MessageBox.Show("Error: No se pudo recuperar la ruta de origen.");
                    return;
                }

                // 2. Calcular las coordenadas de dónde se soltó el mouse
                Point clientPoint = dataGridView1.PointToClient(new Point(e.X, e.Y));
                var hit = dataGridView1.HitTest(clientPoint.X, clientPoint.Y);

                // 3. Verificar si se soltó sobre una fila válida
                if (hit.RowIndex >= 0)
                {
                    var filaDestino = dataGridView1.Rows[hit.RowIndex];

                    //IMPORTANTE: Asegúrate de que "Tipo" y "Ruta" sean los nombres EXACTOS de tus columnas
                    // Si usaste índices (0, 1, 2), puedes cambiar ["Tipo"] por [1] por ejemplo.
                    string tipoDestino = filaDestino.Cells["Tipo"].Value?.ToString() ?? "";
                    string rutaDestinoCarpeta = filaDestino.Cells["Ruta"].Value?.ToString() ?? "";

                    // Alerta de diagnóstico 2: Ver qué datos leyó el programa al soltar
                    // MessageBox.Show($"Origen: {rutaOrigen}\nDestino es: {tipoDestino}\nRuta Destino: {rutaDestinoCarpeta}");

                    // 4. Validar si el destino es una carpeta
                    if (tipoDestino.Contains("Carpeta", StringComparison.OrdinalIgnoreCase))
                    {
                        if (rutaOrigen == rutaDestinoCarpeta)
                        {
                            MessageBox.Show("No puedes mover una carpeta dentro de sí misma.");
                            return;
                        }

                        string nombreElemento = Path.GetFileName(rutaOrigen);
                        string rutaFinal = Path.Combine(rutaDestinoCarpeta, nombreElemento);

                        // 5. Mover físicamente el archivo o carpeta
                        if (Directory.Exists(rutaOrigen))
                        {
                            Directory.Move(rutaOrigen, rutaFinal);
                        }
                        else if (File.Exists(rutaOrigen))
                        {
                            File.Move(rutaOrigen, rutaFinal);
                        }

                        // 6. Refrescar el DataGridView
                        // Asegúrate de que tu método LoadDirectory limpie y cargue el dataGridView1
                        LoadDirectory(_currentPath);

                        MessageBox.Show("¡Elemento movido con éxito!");
                    }
                    else
                    {
                        MessageBox.Show("No puedes soltar el archivo aquí porque el destino no es una carpeta.");
                    }
                }
                else
                {
                    MessageBox.Show("Soltaste el archivo en una zona vacía del DataGridView.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error crítico al mover: {ex.Message}");
            }
        }
        private void MostrarContenidoGrid2(string ruta)
        {
            dataGridView2.Rows.Clear();

            try
            {
                // Recorremos carpetas
                foreach (var d in Directory.GetDirectories(ruta))
                {
                    DirectoryInfo di = new DirectoryInfo(d);

                    int subFolders = 0;
                    int subFiles = 0;

                    try
                    {
                        subFolders = Directory.GetDirectories(di.FullName).Length;
                        subFiles = Directory.GetFiles(di.FullName).Length;
                    }
                    catch { }

                    //Fila de la carpeta
                    dataGridView2.Rows.Add(
                        GetIcon(true, di.FullName),
                        di.Name,
                        $"{subFolders} carpetas, {subFiles} archivos"
                    );

                    //  Archivos dentro de esa carpeta (debajo)
                    foreach (var file in Directory.GetFiles(di.FullName))
                    {
                        FileInfo fi = new FileInfo(file);

                        dataGridView2.Rows.Add(
                            GetIcon(false, fi.FullName),
                            "   -> " + fi.Name,
                            "Archivo"
                        );
                    }
                }

                // Archivos sueltos de la carpeta seleccionada
                foreach (var f in Directory.GetFiles(ruta))
                {
                    FileInfo fi = new FileInfo(f);

                    dataGridView2.Rows.Add(
                        GetIcon(false, fi.FullName),
                        fi.Name,
                        "Archivo"
                    );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo mostrar contenido: " + ex.Message);
            }
        }

        // ================= BOTONES ==================
        private void btnOpen_Click(object sender, EventArgs e)
        {
            using FolderBrowserDialog dlg = new FolderBrowserDialog();
            if (dlg.ShowDialog() == DialogResult.OK)
                LoadDirectory(dlg.SelectedPath);
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            if (_history.Count > 0)
            {
                string prev = _history.Pop();
                LoadDirectory(prev);
            }
        }

        private void btnDrives_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(_currentPath))
                _history.Push(_currentPath);

            dataGridView1.Rows.Clear();
            txtPath.Text = "Equipo";
            _currentPath = "DRIVES";

            foreach (var drive in DriveInfo.GetDrives())
            {
                dataGridView1.Rows.Add(
             idxFolder >= 0 ? imageList1.Images[idxFolder] : null,  // ? Validación
             drive.Name,
             "Unidad",
             "",
             "",
             drive.Name
                 );
            }
        }

        private void txtPath_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                string ruta = txtPath.Text.Trim();

                if (Directory.Exists(ruta))
                {
                    if (!string.IsNullOrEmpty(_currentPath))
                        _history.Push(_currentPath);

                    LoadDirectory(ruta);
                }
                else
                {
                    MessageBox.Show("La ruta no existe", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnllamarFormDataBase_Click(object sender, EventArgs e)
        {
            //  Si ya está abierto, solo traerlo al frente
            if (_formDataBase != null && !_formDataBase.IsDisposed)
            {
                _formDataBase.BringToFront();
                _formDataBase.WindowState = FormWindowState.Normal;
                return;
            }

            //  Si no existe o fue cerrado, crear una nueva instancia
            _formDataBase = new FormDataBase();
            _formDataBase.FormClosed += (s, e) => _formDataBase = null;
            _formDataBase.Show();
        }

        private void btnllamarFormCorrector_Click(object sender, EventArgs e)
        {
            //  Si ya está abierto, solo traerlo al frente
            if (_formCorrector != null && !_formCorrector.IsDisposed)
            {
                _formCorrector.BringToFront();
                _formCorrector.WindowState = FormWindowState.Normal;
                return;
            }

            //  Si no existe o fue cerrado, crear una nueva instancia
            _formCorrector = new FormCorrector();
            _formCorrector.FormClosed += (s, e) => _formCorrector = null;
            _formCorrector.Show();
        }

        private void btnLlamarEditor_Click(object sender, EventArgs e)
        {
            //  Si ya está abierto, solo traerlo al frente
            if (_formEdit != null && !_formEdit.IsDisposed)
            {
                _formEdit.BringToFront();
                _formEdit.WindowState = FormWindowState.Normal;
                return;
            }

            //  Si no existe o fue cerrado, crear una nueva instancia
            _formEdit = new FormEdit();
            _formEdit.FormClosed += (s, e) => _formEdit = null;
            _formEdit.Show();
        }

        private void btnFormGrabador_Click(object sender, EventArgs e)
        {
            //  Si ya está abierto, solo traerlo al frente
            if (_formGrabadora != null && !_formGrabadora.IsDisposed)
            {
                _formGrabadora.BringToFront();
                _formGrabadora.WindowState = FormWindowState.Normal;
                return;
            }

            //  Si no existe o fue cerrado, crear una nueva instancia
            _formGrabadora = new FormGrabadora();
            _formGrabadora.FormClosed += (s, e) => _formGrabadora = null;
            _formGrabadora.Show();
        }
        private void mnuRename_Click(object sender, EventArgs e)
        {
            // Verificar que haya al menos una fila seleccionada
            if (dataGridView1.SelectedRows.Count == 0) return;

            // Obtener la fila seleccionada
            var fila = dataGridView1.SelectedRows[0];

            // Suponiendo que guardas la ruta completa en una columna llamada "Ruta"
            // y el nombre visual en una llamada "Nombre"
            string oldPath = fila.Cells["Ruta"].Value.ToString();
            string nombreActual = fila.Cells["Nombre"].Value.ToString();

            string newName = Microsoft.VisualBasic.Interaction.InputBox(
                "Nuevo nombre:",
                "Renombrar",
                nombreActual);

            if (string.IsNullOrWhiteSpace(newName)) return;

            string newPath = Path.Combine(Path.GetDirectoryName(oldPath), newName);

            try
            {
                if (Directory.Exists(oldPath))
                    Directory.Move(oldPath, newPath);
                else if (File.Exists(oldPath))
                    File.Move(oldPath, newPath);

                // Recargar el directorio para ver los cambios
                LoadDirectory(_currentPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al renombrar: " + ex.Message);
            }
        }
        private void mnuDelete_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0) return;

            var fila = dataGridView1.SelectedRows[0];
            string path = fila.Cells["Ruta"].Value.ToString();
            string nombre = fila.Cells["Nombre"].Value.ToString();

            var result = MessageBox.Show(
                $"¿Eliminar '{nombre}'?",
                "Confirmar",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes) return;

            try
            {
                if (Directory.Exists(path))
                    Directory.Delete(path, true);
                else if (File.Exists(path))
                    File.Delete(path);

                LoadDirectory(_currentPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al eliminar: " + ex.Message);
            }
        }
        private void mnuNewFolder_Click(object sender, EventArgs e)
        {
            // 1. Verificar que estemos en una ruta válida
            if (string.IsNullOrEmpty(_currentPath))
            {
                MessageBox.Show("No hay una ruta actual para crear la carpeta.");
                return;
            }

            // 2. Pedir el nombre de la carpeta al usuario
            string folderName = Microsoft.VisualBasic.Interaction.InputBox(
                "Nombre de la nueva carpeta:",
                "Nueva carpeta",
                "Nueva carpeta");

            // Si el usuario cancela o lo deja en blanco, salimos
            if (string.IsNullOrWhiteSpace(folderName))
                return;

            // 3. Combinar la ruta actual con el nuevo nombre
            string newPath = Path.Combine(_currentPath, folderName);

            try
            {
                // 4. Verificar si ya existe
                if (Directory.Exists(newPath))
                {
                    MessageBox.Show("La carpeta ya existe.");
                    return;
                }

                // 5. Crear la carpeta físicamente
                Directory.CreateDirectory(newPath);

                // 6. Refrescar el DataGridView para que aparezca la nueva carpeta
                LoadDirectory(_currentPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al crear la carpeta: " + ex.Message);
            }
        }


    }
}