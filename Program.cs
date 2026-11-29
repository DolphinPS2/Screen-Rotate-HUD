using System;
using System.Linq;
using System.Windows;

namespace ScreenRotateCli;

public class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Length > 0)
        {
            string cmd = args.First().ToLowerInvariant();
            int cur = DisplayHelper.GetCurrentOrientation();
            int target = cmd switch
            {
                "0" or "up" or "normal" => 0,
                "90" or "left" => 1,
                "180" or "down" or "flip" => 2,
                "270" or "right" => 3,
                "toggle" => cur == 0 ? 1 : 0,
                _ => -1
            };
            if (target != -1) DisplayHelper.SetOrientation(target);
            return;
        }

        var app = new Application();
        app.Run(new RotatorWindow());
    }
}
