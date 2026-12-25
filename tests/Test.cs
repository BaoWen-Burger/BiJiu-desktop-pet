using System;
using System.Diagnostics;
using System.Reflection;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
internal static class Test
{
    [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr proc, int kind);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
    static void Check(bool ok, string what)
    {
        Console.WriteLine((ok ? "PASS " : "FAIL ") + what);
        if (!ok) throw new Exception(what);
    }
    [STAThread]
    static int Main()
    {
        Application.EnableVisualStyles();
        var app = Assembly.LoadFrom("鼻啾桌宠.exe");
        Type type = app.GetType("Pet");
        const BindingFlags flags = BindingFlags.NonPublic|BindingFlags.Instance;
        using (Form pet = (Form)Activator.CreateInstance(type,true))
        {
            Func<string,object> get = n=>type.GetField(n,flags).GetValue(pet);
            Action<string> call = n=>type.GetMethod(n,flags).Invoke(pet,null);
            var tray = (NotifyIcon)get("tray");
            var menu = (ContextMenuStrip)get("menu");
            var timer = (Timer)get("timer");
            var size = (ToolStripMenuItem)get("sizes");
            pet.Show();
            Application.DoEvents();
            Console.WriteLine(pet.Bounds);
            Check(pet.Visible && pet.TopMost && tray.Visible && timer.Enabled,"startup");
            Check(pet.Width >= 200 && pet.Height >= 240 && pet.Bottom <= Screen.PrimaryScreen.WorkingArea.Bottom,"bounds");
            IntPtr point = new IntPtr(108+(140<<16));
            SendMessage(pet.Handle,0x201,(IntPtr)1,point);
            SendMessage(pet.Handle,0x202,IntPtr.Zero,point);
            Check((int)get("row")==4 && (int)get("clicks")==1, "click");
            for(int i=0;i<6;i++) call("Advance");
            Check((int)get("row")==0, "jump and settle");
            int previous = pet.Width;
            size.DropDownItems[3].PerformClick();
            Console.WriteLine("resize: {0} {1} {2} {3}",pet.Bounds,get("sizeIndex"),Screen.PrimaryScreen.WorkingArea,type.GetMethod("CanvasSize",flags).Invoke(pet,null));
            Check(pet.Width>previous && pet.Bottom<=Screen.PrimaryScreen.WorkingArea.Bottom, "resize");
            for (int i=0;i<4;i++) {
                size.DropDownItems[i].PerformClick();
                Check(pet.Size.Equals(type.GetMethod("CanvasSize",flags).Invoke(pet,null)), "size "+i);
            }
            size.DropDownItems[1].PerformClick();
            var quiet = (ToolStripMenuItem)get("quiet");
            quiet.PerformClick();
            Check(!timer.Enabled, "quiet");
            quiet.PerformClick();
            Check(timer.Enabled, "resume");
            ((ToolStripMenuItem)get("pin")).PerformClick();
            Check(!pet.TopMost,"unpin");
            menu.Items[0].PerformClick();
            Check(!pet.Visible && !timer.Enabled && tray.Visible, "hide");
            call("RequestReturn");
            Application.DoEvents();
            Check(pet.Visible && timer.Enabled, "restore");
            using(var image = new Bitmap(216,244,PixelFormat.Format32bppPArgb))
            {
                using(var g = Graphics.FromImage(image))
                {
                    g.DrawImage((Bitmap)get("atlas"),new Rectangle(12,54,192,208),0,624,192,208,GraphicsUnit.Pixel);
                    type.GetMethod("DrawNote",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{g,"右键点我就能退出"});
                }
                image.Save("sample.png");
            }
            var proc=Process.GetCurrentProcess().Handle;
            int before=GetGuiResources(proc,0);
            for (int j=0;j<160;j++) call("Advance");
            Check(GetGuiResources(proc,0)<=before+4, "GDI handles");
            menu.Items[menu.Items.Count-1].PerformClick();
            Application.DoEvents();
            Check(pet.IsDisposed && !tray.Visible,"quit");
        }
        return 0;
    }
}
