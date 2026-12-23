using System;
using System.IO;
using Everlife.Core;

/// <summary>Compares Assets/Everlife/Game with files written by the .mjs scripts next to this one. Usage: x.exe everlife-data.json camera camera.json</summary>
static class Program
{
    static int Main(string[] a)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8; Db.Load(File.ReadAllText(a[0]));
        switch (a[1]) { case "camera": return CameraCheck.Run(a[2]) > 0 ? 1 : 0; case "build": return BuildCheck.Run(a[2]) > 0 ? 1 : 0; case "ui": return UiCheck.Run(a[2]) > 0 ? 1 : 0; default: Console.WriteLine("unknown check " + a[1]); return 2; }
    }
}
