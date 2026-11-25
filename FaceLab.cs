using System.Security.Cryptography;
using System.Text;
using OpenCvSharp;
using OpenCvSharp.Face;

namespace FaceRecognition;

public sealed class FaceLab : IDisposable
{
    readonly CascadeClassifier detector;
    LBPHFaceRecognizer? trained;
    readonly Dictionary<string,List<Mat>> classes = new(StringComparer.OrdinalIgnoreCase);
    string[] labels=[];
    readonly HashSet<string> hashes=[];
    public bool Trained=>trained!=null;
    public bool Ready=>classes.Count>=2 && classes.Values.All(x=>x.Count>=2);
    public IEnumerable<string> Inventory=>classes.OrderBy(p=>p.Key).Select(p=>
        $"{p.Key}   ·   {p.Value.Count} örnek"+(p.Value.Count<2?"   (1 eksik)":""));
    public string Requirement=>classes.Count<2?$"{2-classes.Count} etiket daha gerekli. Her etiket için 2 farklı kare.":
        Ready?"Eğitim örnekleri yeterli.":"Eksik örneği olan etiketleri tamamlayın.";

    public FaceLab(string cascade)
    {
        if(!File.Exists(cascade))throw new FileNotFoundException("Yüz algılama modeli bulunamadı. Assets/frontalface.xml dosyasını geri yükleyin.");
        detector=new CascadeClassifier(cascade);
        if(detector.Empty())throw new InvalidDataException("Algılama modeli okunamadı.");
    }
    public Rect[] Detect(Mat frame)
    {
        using var gray=new Mat();
        Cv2.CvtColor(frame,gray,ColorConversionCodes.BGR2GRAY);
        Cv2.EqualizeHist(gray,gray);
        var candidates=detector.DetectMultiScale(gray,1.08,7,minSize:new OpenCvSharp.Size(45,45));
        var faces=new List<Rect>();
        foreach(var candidate in candidates.OrderByDescending(r=>r.Width*r.Height))
        {
            bool overlaps=faces.Any(other=>{
                var intersection=Rect.Intersect(candidate,other);
                double area=intersection.Width*intersection.Height;
                return area>0.35*(candidate.Width*candidate.Height+other.Width*other.Height-area);
            });
            if(!overlaps)faces.Add(candidate);
        }
        return faces.ToArray();
    }
    static Mat Normalize(Mat image,Rect region)
    {
        using var face=new Mat(image,region);
        using var gray=new Mat();Cv2.CvtColor(face,gray,ColorConversionCodes.BGR2GRAY);
        var result=new Mat();Cv2.Resize(gray,result,new OpenCvSharp.Size(120,120));
        Cv2.EqualizeHist(result,result);
        return result;
    }
    public void Add(string name,Mat image, Rect[] regions,string? localFolder=null)
    {
        if(regions.Length!=1)throw new InvalidOperationException("Örnek eklemek için karede yalnız bir yüz görünmeli.");
        name=name.Trim().Normalize();
        if(name.Length is 0 or >32 || name.Any(char.IsControl))throw new ArgumentException("1–32 karakterlik bir etiket girin.");
        using var sample=Normalize(image,regions[0]);
        Cv2.ImEncode(".png",sample,out var bytes);
        string hash=Convert.ToHexString(SHA256.HashData(bytes));
        if(hashes.Contains(hash))throw new InvalidOperationException("Bu kare zaten eklendi. Farklı bir örnek seçin.");
        name=classes.Keys.FirstOrDefault(k=>StringComparer.OrdinalIgnoreCase.Equals(k,name))??name;
        if(localFolder!=null)
        {
            var group=Path.Combine(localFolder,Convert.ToHexString(Encoding.UTF8.GetBytes(name)));
            Directory.CreateDirectory(group);
            var path=Path.Combine(group,hash+".png");
            var temp=path+"."+Guid.NewGuid()+".tmp";
            try {File.WriteAllBytes(temp,bytes);File.Move(temp,path);}
            finally {if(File.Exists(temp))File.Delete(temp);}
        }
        Store(name,sample,hash);
        trained?.Dispose();trained=null;
    }
    void Store(string name,Mat sample,string hash)
    {
        if(!hashes.Add(hash))return;
        if(!classes.TryGetValue(name,out var group))classes[name]=group=[];
        group.Add(sample.Clone());
    }
    public void LoadLocal(string folder)
    {
        if(!Directory.Exists(folder))return;
        foreach(var group in Directory.EnumerateDirectories(folder))
        {
            string name=Encoding.UTF8.GetString(Convert.FromHexString(Path.GetFileName(group)));
            foreach(var path in Directory.EnumerateFiles(group,"*.png"))
            {
                var bytes=File.ReadAllBytes(path);
                using var img=Cv2.ImDecode(bytes,ImreadModes.Grayscale);
                if(img.Empty() || img.Width!=120 || img.Height!=120)throw new InvalidDataException("Yerel örnek okunamıyor: "+name);
                Store(name,img,Convert.ToHexString(SHA256.HashData(bytes)));
            }
        }
    }
    public void Train()
    {
        if(!Ready)throw new InvalidOperationException(Requirement);
        var names=classes.Keys.Order().ToArray();
        var model=LBPHFaceRecognizer.Create(1,8,8,8);
        try {model.Train(names.SelectMany(n=>classes[n]),names.SelectMany((n,i)=>classes[n].Select(_=>i)));}
        catch {model.Dispose();throw;}
        trained?.Dispose();trained=model;labels=names;
    }
    public (string Label,double Distance) Predict(Mat image,Rect region)
    {
        if(trained==null)throw new InvalidOperationException("Önce modeli eğitin.");
        using var face=Normalize(image,region);
        trained.Predict(face,out var index,out var distance);
        return (distance<=90 && index>=0?labels[index]:"Bilinmiyor",distance);
    }
    public void Dispose()
    {
        detector.Dispose();trained?.Dispose();foreach(var mat in classes.Values.SelectMany(x=>x))mat.Dispose();
    }
}