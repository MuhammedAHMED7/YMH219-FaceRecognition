using OpenCvSharp;

namespace FaceRecognition;

public sealed class MainForm : Form
{
    static string Asset(string name)=>Path.Combine(AppContext.BaseDirectory,"Assets",name);
    static readonly string Local=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YMH219","FaceLab","samples");
    readonly PictureBox preview=new(){Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(24,43,54)};
    readonly TextBox label=new(){Width=132,MaxLength=32,PlaceholderText="Kişi etiketi"};
    readonly ListBox list=new(){Dock=DockStyle.Fill,BorderStyle=BorderStyle.None};
    readonly Label hint=new(){Dock=DockStyle.Bottom,Height=63},status=StudioUi.Status();
    readonly SemaphoreSlim cameraAccess = new(1);
    FaceLab? lab;
    CancellationTokenSource? captureSession;
    Mat? frame;
    Rect[] regions=[];
    bool demo;
    public MainForm()
    {
        StudioUi.Window(this,"Fırat Face Lab  /  Yerel yüz çalışması");
        var bar=StudioUi.Bar();
        bar.Controls.AddRange([StudioUi.Button("Görüntü seç",(_,_)=>OpenImage()),StudioUi.Button("Kamera başlat",(_,_)=>Guard(CameraOn)),
            StudioUi.Button("Kamera durdur",(_,_)=>{CameraOff();status.Text="Kamera durduruldu.";}),
            StudioUi.Button("Sentetik demo",(_,_)=>Guard(Demo)),StudioUi.Button("Yerel örnekler",(_,_)=>Guard(()=>Switch(false)))]);
        var tools=StudioUi.Bar();
        tools.Controls.AddRange([StudioUi.Tag("Etiket"),label,StudioUi.Button("Örnek ekle",(_,_)=>Guard(Add)),
            StudioUi.Button("Modeli eğit",(_,_)=>Guard(Train)),StudioUi.Button("Test karesi",(_,_)=>Guard(()=>LoadImage(Asset("Demo/Ada-test.jpg"))))]);
        var side=new Panel{Dock=DockStyle.Right,Width=222,Padding=new Padding(12),BackColor=Color.White};
        side.Controls.Add(list);side.Controls.Add(hint);side.Controls.Add(new Label{Text="EĞİTİM ÖRNEKLERİ",Dock=DockStyle.Top,Height=34,ForeColor=StudioUi.Accent});
        list.SelectedIndexChanged+=(_,_)=>{if(list.SelectedItem is string row)label.Text=row.Split("   ·   ")[0];};
        Controls.AddRange([preview,side,tools,bar,StudioUi.Header("Fırat Face Lab"),status]);
        Load+=(_,_)=>Guard(()=>Switch(false));
    }
    void Guard(Action action)
    {
        try {action();}
        catch(Exception ex){status.Text="İşlem tamamlanamadı  ·  "+ex.GetBaseException().Message;}
    }
    void Switch(bool synthetic)
    {
        var next=new FaceLab(Asset("frontalface.xml"));
        try {if(!synthetic)next.LoadLocal(Local);}
        catch{next.Dispose();throw;}
        lab?.Dispose();lab=next;demo=synthetic;CameraOff();
        frame?.Dispose();frame=null;regions=[];SetPreview(null);
        label.Clear();UpdateList();status.Text="Algılama hazır  ·  Bir görüntü seçin veya kamerayı başlatın.";
    }
    void Demo()
    {
        Switch(true);
        foreach(var name in new[]{"Ada","Ege"})
            foreach(var n in new[]{1,2})
            {
                using var img=Cv2.ImRead(Asset($"Demo/{name}-egitim{n}.jpg"));
                lab!.Add(name,img,lab.Detect(img));
            }
        UpdateList();LoadImage(Asset("Demo/Ada-test.jpg"));
    }
    void UpdateList()
    {
        list.Items.Clear();if(lab==null)return;
        list.Items.AddRange(lab.Inventory.ToArray());
        hint.Text=(demo?"Sentetik örnekler":"Yerel örnekler")+"\n"+lab.Requirement;
    }
    void OpenImage()
    {
        using var d=new OpenFileDialog{Filter="Görüntü|*.jpg;*.jpeg;*.png;*.bmp"};
        if(d.ShowDialog(this)==DialogResult.OK)Guard(()=>LoadImage(d.FileName));
    }
    internal void LoadImage(string path)
    {
        CameraOff();
        using var img=Cv2.ImDecode(File.ReadAllBytes(path),ImreadModes.Color);
        if(img.Empty())throw new IOException("Görsel okunamadı.");ShowFrame(img);
    }
    void ShowFrame(Mat img)
    {
        if(lab==null)throw new InvalidOperationException("Algılama modeli hazır değil.");
        frame?.Dispose();frame=img.Clone();regions=lab.Detect(frame);Render();
    }
    void Render()
    {
        if(frame==null || lab==null)return;
        using var output=frame.Clone();
        var results=new List<string>();
        foreach(var rect in regions)
        {
            var mark=lab.Trained?new Scalar(106,229,158):new Scalar(47,193,255);
            Cv2.Rectangle(output,rect,mark,3);
            if(lab.Trained)
            {
                var result=lab.Predict(frame,rect);
                results.Add($"{result.Label}  ·  LBPH uzaklığı {result.Distance:F1}");
            }
        }
        using var stream=new MemoryStream(output.ToBytes(".bmp"));
        using var decoded=new Bitmap(stream);
        var display = new Bitmap(decoded);
        using (var graphics = Graphics.FromImage(display))
        using (var font = new Font("Segoe UI", Math.Clamp(display.Width / 42f, 12, 32), FontStyle.Bold, GraphicsUnit.Pixel))
        using (var background = new SolidBrush(Color.FromArgb(230, 18, 39, 52)))
        using (var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
        {
            for (int i = 0; i < regions.Length; i++)
            {
                var rect = regions[i];
                string caption = lab.Trained ? results[i] : $"Yüz {i + 1}";
                var measured = graphics.MeasureString(caption, font);
                float width = Math.Min(display.Width, measured.Width + 14);
                float height = measured.Height + 6;
                float x = Math.Clamp(rect.X, 0, display.Width - width);
                float y = rect.Y >= height ? rect.Y - height : rect.Y;
                graphics.FillRectangle(background, x, y, width, height);
                graphics.DrawString(caption, font, Brushes.White, new RectangleF(x + 6, y + 3, width - 10, height - 3), format);
            }
        }
        SetPreview(display);
        status.Text=(lab.Trained?"Tanıma":"Algılama")+"   ·   "+regions.Length+" yüz"+
          (results.Count>0?"   |   "+string.Join("   /   ",results):lab.Trained?"":"   |   Model henüz eğitilmedi.");
    }
    void SetPreview(Bitmap? bmp){var old=preview.Image;preview.Image=bmp;old?.Dispose();}
    void Add()
    {
        if(frame==null || lab==null)throw new InvalidOperationException("Önce tek yüz içeren bir görüntü seçin.");
        lab.Add(label.Text,frame,regions,demo?null:Local);UpdateList();Render();
    }
    void Train(){if(lab==null)throw new InvalidOperationException("Algılama modeli hazır değil.");lab.Train();Render();if(frame==null)status.Text="Model eğitildi  ·  Test görselini seçin.";}
    void CameraOn()
    {
        if (captureSession != null) return;
        captureSession = new CancellationTokenSource();
        status.Text = "Kamera açılıyor…";
        _ = ReadCameraAsync(captureSession);
    }

    async Task ReadCameraAsync(CancellationTokenSource session)
    {
        var token = session.Token;
        try
        {
            await Task.Run(async () =>
            {
                await cameraAccess.WaitAsync(token);
                try
                {
                    using var device = new VideoCapture(0, VideoCaptureAPIs.DSHOW);
                    if (!device.IsOpened()) throw new IOException("Kamera açılamadı. Windows kamera iznini ve aygıtı kontrol edin.");
                    using var next = new Mat();
                    while (!token.IsCancellationRequested)
                    {
                        if (!device.Read(next) || next.Empty()) throw new IOException("Kamera görüntü vermedi.");
                        await InvokeAsync(() =>
                        {
                            if (captureSession == session) ShowFrame(next);
                        }, token);
                        await Task.Delay(150, token);
                    }
                }
                finally { cameraAccess.Release(); }
            }, token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (captureSession == session && !IsDisposed)
                status.Text = "Kamera hatası  ·  " + ex.GetBaseException().Message;
        }
        finally
        {
            if (captureSession == session) captureSession = null;
            session.Dispose();
        }
    }

    void CameraOff()
    {
        var previous = captureSession;
        captureSession = null;
        previous?.Cancel();
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing){CameraOff();frame?.Dispose();lab?.Dispose();SetPreview(null);}
        base.Dispose(disposing);
    }
}