namespace FaceRecognition;

public sealed class MainForm : Form
{
    public MainForm()
    {
        Text = "FaceRecognition";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    }
}
