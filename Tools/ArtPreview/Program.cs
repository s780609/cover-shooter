using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using CoverShooter.Art;

namespace CoverShooter.Tools
{
    /// <summary>
    /// 把 Figures 裡的每個造型輸出成透明背景 PNG。用法：dotnet run --project Tools/ArtPreview -- 輸出資料夾
    /// 加上 --character 改成輸出主角的六張圖，檔名就是遊戲會讀的名稱：
    /// dotnet run --project Tools/ArtPreview -- --character Assets/StreamingAssets/Characters/bunny
    /// </summary>
    internal static class Program
    {
        private const float PixelsPerUnit = 256f;

        private static void Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--character")
            {
                ExportCharacter(args[1]);
                return;
            }
            string folder = args.Length > 0 ? args[0] : "Builds/ArtPreview";
            Directory.CreateDirectory(folder);
            foreach (MethodInfo method in typeof(Figures).GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (method.ReturnType != typeof(Drawing))
                    continue;
                if (method.GetParameters().Length == 0)
                    Save(folder, method.Name, ((Drawing)method.Invoke(null, null)).Render(PixelsPerUnit));
                else
                    for (int stage = 0; stage < 4; stage++)
                        Save(folder, method.Name + stage, ((Drawing)method.Invoke(null, new object[] { stage })).Render(PixelsPerUnit));
            }
            Save(folder, "Background", Scenery.Background(120f));
            Save(folder, "Vignette", Scenery.Vignette(16f));
        }

        private static void ExportCharacter(string folder)
        {
            const float pixelsPerUnit = 192f;
            Directory.CreateDirectory(folder);
            foreach ((string name, Drawing drawing) in new[]
            {
                ("peek", Figures.PlayerPeeking()), ("duck", Figures.PlayerDucking()),
                ("upper_arm", Figures.PlayerUpperArm()), ("forearm", Figures.PlayerForearm()),
                ("gun", Figures.PlayerGun()), ("magazine", Figures.PlayerMagazine()),
            })
            {
                Bitmap bitmap = drawing.Render(pixelsPerUnit);
                WritePng(Path.Combine(folder, name + ".png"), bitmap);
                // 這三個數字要和 character.json 裡同一張圖的設定一致
                Console.WriteLine($"{name,-10} height {bitmap.Height / pixelsPerUnit:0.####}  pivotX {bitmap.PivotX:0.####}  pivotY {bitmap.PivotY:0.####}");
            }
        }

        private static void Save(string folder, string name, Bitmap bitmap)
        {
            string path = Path.Combine(folder, name + ".png");
            WritePng(path, bitmap);
            Console.WriteLine($"{path} {bitmap.Width}x{bitmap.Height}");
        }

        private static void WritePng(string path, Bitmap bitmap)
        {
            using var raw = new MemoryStream();
            using (var zlib = new ZLibStream(raw, CompressionLevel.Optimal, true))
            {
                int stride = bitmap.Width * 4;
                for (int y = bitmap.Height - 1; y >= 0; y--)
                {
                    zlib.WriteByte(0);
                    zlib.Write(bitmap.Rgba, y * stride, stride);
                }
            }

            var header = new byte[13];
            BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(0), bitmap.Width);
            BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), bitmap.Height);
            header[8] = 8;
            header[9] = 6;

            using FileStream file = File.Create(path);
            file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            WriteChunk(file, "IHDR", header);
            WriteChunk(file, "IDAT", raw.ToArray());
            WriteChunk(file, "IEND", Array.Empty<byte>());
        }

        private static void WriteChunk(Stream file, string type, byte[] data)
        {
            var body = new byte[4 + data.Length];
            Encoding.ASCII.GetBytes(type).CopyTo(body, 0);
            data.CopyTo(body, 4);
            var number = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
            file.Write(number);
            file.Write(body);
            BinaryPrimitives.WriteUInt32BigEndian(number, Crc32(body));
            file.Write(number);
        }

        private static uint Crc32(byte[] data)
        {
            uint crc = 0xffffffff;
            foreach (byte b in data)
            {
                crc ^= b;
                for (int i = 0; i < 8; i++)
                    crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xedb88320 : crc >> 1;
            }
            return ~crc;
        }
    }
}
