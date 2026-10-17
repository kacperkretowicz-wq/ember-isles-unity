using System;using System.IO;using System.Text;using Ember.SceneBuild;using UnityEngine;
// Exports the C# ground sampler, without creating textures, scenes or starting Unity.
class Meadow {
 static int Main(string[] args) {
  var reg=AssetRegistry.Parse(File.ReadAllText(W1StartComposition.RegistryPath));var style=reg.Get("trawa");
  const int w=2048,h=1536;var rgb=new byte[w*h*3];
  var inside=AssetRegistry.ParseColor(style.StyleText("kolor","#B0CA83"));
  var outside=AssetRegistry.ParseColor(style.StyleText("kolor_poza","#A8C17E"));
  for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
   float wx=(x/(float)(w-1)-.5f)*30,wy=(y/(float)(h-1)-.5f)*22-8.45f;
   float gx=wx-wy/.65f,gy=-wx-wy/.65f;var c=gx>=0&&gx<=20&&gy>=0&&gy<=20?inside:outside;
   var baseColor=(Color32)new Color((float)c[0],(float)c[1],(float)c[2],1);
   var pixel=W1GroundSurface.MeadowPixel(wx,wy,baseColor,(float)style.StyleNumber("amplituda_r9",7));
   int i=((h-y-1)*w+x)*3;rgb[i]=pixel.r;rgb[i+1]=pixel.g;rgb[i+2]=pixel.b;
  }
  using(var f=File.Create(Path.Combine(args[0],"meadow.ppm"))) {
   var header=Encoding.ASCII.GetBytes("P6\n"+w+" "+h+"\n255\n");f.Write(header,0,header.Length);f.Write(rgb,0,rgb.Length);
  }
  Console.WriteLine("Ground sampler C#: "+w+"x"+h+" pixels exported; NOT Unity render");return 0;
 }
}
