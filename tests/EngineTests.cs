using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using LiteReader.App;
using LiteReader.Pdf;

/// <summary>
/// 引擎自检：直接跑 PdfEngine 的公开 API，覆盖打开、页面尺寸、旋转、文本、瓦片渲染。
/// 用法: EngineTests.exe &lt;sample.pdf&gt; [tiles|rendernow|both]
/// </summary>
internal static class EngineTests
{
    private static int _failures;

    private static void Check(bool condition, string name, string detail)
    {
        if (condition)
        {
            Console.WriteLine("  ok   " + name + (detail == null ? "" : "  (" + detail + ")"));
        }
        else
        {
            _failures++;
            Console.WriteLine("  FAIL " + name + (detail == null ? "" : "  (" + detail + ")"));
        }
    }

    /// <summary>更新检查的版本解析：只验证纯逻辑，不访问网络。</summary>
    private static void TestUpdateChecker()
    {
        Console.WriteLine("update checker");
        Version v;
        Check(UpdateChecker.TryParseTag("v1.2.3", out v) && v.Equals(new Version(1, 2, 3, 0)),
            "parse v1.2.3", v == null ? "null" : v.ToString());
        Check(UpdateChecker.TryParseTag("1.2", out v) && v.Equals(new Version(1, 2, 0, 0)),
            "parse 1.2", v == null ? "null" : v.ToString());
        Check(UpdateChecker.TryParseTag("V1.2.3.4", out v) && v.Equals(new Version(1, 2, 3, 4)),
            "parse V1.2.3.4", v == null ? "null" : v.ToString());
        Check(UpdateChecker.TryParseTag("v1.2.3-beta.2", out v) && v.Equals(new Version(1, 2, 3, 0)),
            "parse prerelease suffix", v == null ? "null" : v.ToString());
        Check(!UpdateChecker.TryParseTag("release-1.2.3", out v), "reject non-version tag", null);
        Check(!UpdateChecker.TryParseTag("v", out v), "reject bare v", null);
        Check(UpdateChecker.Compare(new Version(1, 0, 0), new Version(1, 0, 1)) < 0,
            "compare older < newer", null);
        Check(UpdateChecker.Compare(new Version(1, 0, 0, 0), new Version(1, 0)) == 0,
            "compare pads missing parts", null);
        Check(UpdateChecker.FormatVersion(new Version(1, 0, 0, 0)) == "v1.0.0",
            "format version", UpdateChecker.FormatVersion(new Version(1, 0, 0, 0)));
        Check(UpdateChecker.ExtractTag(new Uri("https://github.com/zalexk/LiteReader/releases/tag/v1.2.3")) == "v1.2.3",
            "extract tag from url", null);
    }

    /// <summary>用本地 HTTP 服务模拟 GitHub 的 302，验证跳转解析不依赖外网。</summary>
    private static void TestUpdateHttp()
    {
        TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        string failure = null;
        try
        {
            listener.Start();
        }
        catch (Exception ex)
        {
            failure = ex.Message;
        }
        Check(failure == null, "update test server starts", failure);
        if (failure != null) return;

        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        Thread server = new Thread(delegate()
        {
            try
            {
                using (TcpClient client = listener.AcceptTcpClient())
                {
                    client.ReceiveTimeout = 5000;
                    using (NetworkStream stream = client.GetStream())
                    {
                        byte[] request = new byte[1024];
                        stream.Read(request, 0, request.Length);
                        string response = "HTTP/1.1 302 Found\r\n" +
                            "Location: /releases/tag/v9.9.9\r\n" +
                            "Content-Length: 0\r\n" +
                            "Connection: close\r\n\r\n";
                        byte[] bytes = Encoding.ASCII.GetBytes(response);
                        stream.Write(bytes, 0, bytes.Length);
                    }
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                listener.Stop();
            }
        });
        server.IsBackground = true;
        server.Start();

        UpdateCheckResult result = UpdateChecker.Check(new Version(1, 0, 0),
            "http://127.0.0.1:" + port + "/latest");
        listener.Stop();
        server.Join(10000);

        Check(result.Success, "redirect check succeeds", result.Error);
        Check(result.UpdateAvailable, "redirect finds newer version", result.LatestTag);
        Check(result.LatestTag == "v9.9.9", "redirect tag parsed", result.LatestTag);
        Check(result.ReleaseUrl == "https://github.com/zalexk/LiteReader/releases/tag/v9.9.9",
            "redirect url rebuilt from tag", result.ReleaseUrl);
    }

    private static List<TileRequest> BuildTiles(int page, double zoom, int viewportWidth, int viewportHeight)
    {
        List<TileRequest> list = new List<TileRequest>();
        SizeF size = new SizeF(800, 600);
        int devW = (int)Math.Ceiling(size.Width * zoom);
        int devH = (int)Math.Ceiling(size.Height * zoom);
        int cols = (devW + 511) / 512;
        int rows = (devH + 511) / 512;
        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                TileRequest request = new TileRequest();
                request.Page = page;
                request.Col = col;
                request.Row = row;
                request.Key = new TileKey(page, (int)Math.Round(zoom * 1000), col, row);
                int destW = Math.Min(512, devW - col * 512);
                int destH = Math.Min(512, devH - row * 512);
                request.DestW = destW;
                request.DestH = destH;
                request.SrcX = (float)(col * 512 / zoom);
                request.SrcY = (float)(row * 512 / zoom);
                request.SrcW = (float)(destW / zoom);
                request.SrcH = (float)(destH / zoom);
                list.Add(request);
            }
        }
        return list;
    }

    private static void DumpTile(TileRequest r)
    {
        Console.WriteLine(string.Format("       tile p={0} c={1} r={2} src=({3:F1},{4:F1},{5:F1}x{6:F1}) dest={7}x{8}",
            r.Page, r.Col, r.Row, r.SrcX, r.SrcY, r.SrcW, r.SrcH, r.DestW, r.DestH));
    }

    private static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("usage: EngineTests.exe <sample.pdf> [tiles|rendernow|both]");
            return 2;
        }
        string pdf = Path.GetFullPath(args[0]);
        string mode = args.Length > 1 ? args[1] : "both";

        TestUpdateChecker();
        TestUpdateHttp();

        if (mode == "compose")
        {
            Console.WriteLine("compose start, pdf=" + pdf);
            string loadError;
            if (!ResourceDll.EnsureLoaded(out loadError)) { Console.WriteLine("load fail " + loadError); return 3; }
            double zoom = args.Length > 2 ? double.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : 2.0;
            int pg = args.Length > 3 ? int.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : 0;
            using (PdfEngine eng = new PdfEngine())
            {
                Console.WriteLine("compose opening");
                eng.Open(pdf, null);
                Console.WriteLine("compose opened, pages=" + eng.PageCount);
                SizeF size = eng.GetPageSize(pg);
                Console.WriteLine(string.Format("compose size={0}x{1}", size.Width, size.Height));
                int devW = (int)Math.Round(size.Width * zoom);
                int devH = (int)Math.Round(size.Height * zoom);
                int cols = (devW + 511) / 512;
                int rows = (devH + 511) / 512;
                List<TileRequest> tiles = new List<TileRequest>();
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        int destW = Math.Min(512, devW - c * 512);
                        int destH = Math.Min(512, devH - r * 512);
                        TileRequest t = new TileRequest();
                        t.Key = new TileKey(pg, (int)Math.Round(zoom * 1000), c, r);
                        t.Page = pg; t.Col = c; t.Row = r;
                        t.SrcX = (float)(c * 512 / zoom);
                        t.SrcY = (float)(r * 512 / zoom);
                        t.SrcW = (float)(destW / zoom);
                        t.SrcH = (float)(destH / zoom);
                        t.DestW = destW; t.DestH = destH;
                        tiles.Add(t);
                    }
                }
                Console.WriteLine("compose rendering " + tiles.Count + " tiles");
                List<TileResult> results = eng.RenderNow(tiles, 20000);
                Console.WriteLine(string.Format("compose page={0} zoom={1} dev={2}x{3} tiles={4} got={5}",
                    pg, zoom, devW, devH, tiles.Count, results.Count));
                using (Bitmap canvas = new Bitmap(devW, devH, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(canvas))
                    {
                        g.Clear(Color.White);
                        foreach (TileResult res in results)
                        {
                            if (res.Bitmap == null) continue;
                            g.DrawImage(res.Bitmap, res.Request.Col * 512, res.Request.Row * 512);
                        }
                    }
                    string shot = Path.Combine("out", "compose-" + zoom.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ".png");
                    canvas.Save(shot, System.Drawing.Imaging.ImageFormat.Png);
                    Console.WriteLine("saved " + shot);
                }
                foreach (TileResult res in results) { if (res.Bitmap != null) res.Bitmap.Dispose(); }
            }
            return 0;
        }

        string error;
        if (!ResourceDll.EnsureLoaded(out error))
        {
            Console.WriteLine("engine load FAILED: " + error);
            return 3;
        }
        Console.WriteLine("engine   " + ResourceDll.LoadedPath);

        PdfEngine engine = new PdfEngine();
        try
        {
            engine.Open(pdf, null);
            Console.WriteLine("document " + pdf);
            Console.WriteLine("pages    " + engine.PageCount);
            for (int i = 0; i < engine.PageCount; i++)
            {
                Console.Out.Flush();
                Console.WriteLine("  step: GetPageSize(" + i + ")");
                SizeF s = engine.GetPageSize(i);
                Console.Out.Flush();
                Console.WriteLine("  step: GetRotation(" + i + ")");
                int rotation = engine.GetRotation(i);
                Console.WriteLine(string.Format("  page {0}: {1:F1} x {2:F1} pt, rotation={3}", i, s.Width, s.Height, rotation));
            }

            Check(engine.PageCount > 0, "page count > 0", null);
            SizeF first = engine.GetPageSize(0);
            Check(first.Width > 0 && first.Height > 0, "page size positive", first.Width + "x" + first.Height);

            // 打开失败不能等同于“关闭当前文档”：失败后原文档仍应可用。
            string badPath = Path.Combine(Path.GetTempPath(), "litereader-invalid-open.txt");
            File.WriteAllText(badPath, "not a pdf");
            int pagesBefore = engine.PageCount;
            bool invalidFailed = false;
            try
            {
                engine.Open(badPath, null);
            }
            catch (PdfEngineException)
            {
                invalidFailed = true;
            }
            finally
            {
                try { File.Delete(badPath); }
                catch (Exception) { }
            }
            Check(invalidFailed, "invalid open throws", null);
            Check(engine.PageCount == pagesBefore && engine.PageCount > 0,
                "invalid open preserves document", "pages=" + engine.PageCount);

            // pdfium 按 UTF-8 解释文件路径，中文路径必须可打开。
            string unicodePath = Path.Combine(Path.GetTempPath(),
                "litereader-中文-" + Guid.NewGuid().ToString("N") + ".pdf");
            File.Copy(pdf, unicodePath, true);
            using (PdfEngine unicodeEngine = new PdfEngine())
            {
                unicodeEngine.Open(unicodePath, null);
                Check(unicodeEngine.PageCount > 0, "unicode path open", unicodePath);
            }
            try { File.Delete(unicodePath); }
            catch (Exception) { }

            int chars = engine.GetCharCount(0);
            Console.WriteLine("chars    page0=" + chars);
            if (chars > 0)
            {
                int take = Math.Min(48, chars);
                string text = engine.GetText(0, 0, take);
                Console.WriteLine("text     '" + text.Replace("\r", "\\r").Replace("\n", "\\n") + "'");
                Check(!string.IsNullOrEmpty(text), "text extraction", null);
                Check(text.IndexOf("4:3") >= 0, "text contains '4:3'", null);

                RectangleF? box = engine.GetCharBox(0, 0);
                Check(box.HasValue && box.Value.Width > 0, "char box", box.HasValue ? box.Value.ToString() : "null");

                // 命中测试坐标系探测：y 向上(page) 还是 y 向下(display)？
                SizeF size = engine.GetPageSize(0);
                RectangleF cb = box.HasValue ? box.Value : new RectangleF(0, 0, 0, 0);
                double cx = cb.X + cb.Width / 2;
                double cyUp = cb.Y + cb.Height / 2;
                double cyDown = size.Height - cyUp;
                int hitUp = engine.GetCharIndexAtPos(0, cx, cyUp, 3);
                int hitDown = engine.GetCharIndexAtPos(0, cx, cyDown, 3);
                Console.WriteLine(string.Format("hit      y-up({0:F1},{1:F1})={2}  y-down({0:F1},{3:F1})={4}",
                    cx, cyUp, hitUp, cyDown, hitDown));
                Check(hitUp == 0 || hitDown == 0, "hit test finds char 0", "up=" + hitUp + " down=" + hitDown);

                int wordStart, wordCount;
                bool word = engine.GetWordRange(0, 0, out wordStart, out wordCount);
                Check(word && wordCount > 0, "word range at char 0", "start=" + wordStart + " count=" + wordCount);

                RectangleF[] rects = engine.GetSelectionRects(0, 0, Math.Min(30, chars));
                Check(rects.Length > 0, "selection rects", rects.Length + " rects");
            }

            List<TileRequest> tiles = BuildTiles(0, 1.0, 900, 700);

            if (mode == "tiles" || mode == "both")
            {
                Console.WriteLine("render   RequestRender (worker thread)");
                int received = 0;
                int total = tiles.Count;
                ManualResetEvent done = new ManualResetEvent(false);
                object gate = new object();
                List<string> errors = new List<string>();
                engine.TileReady += delegate(TileResult result)
                {
                    lock (gate)
                    {
                        received++;
                        if (result == null || result.Bitmap == null)
                        {
                            errors.Add("null tile");
                        }
                        else if (result.Bitmap.Width != result.Request.DestW)
                        {
                            errors.Add("bad width");
                        }
                        if (received >= total) done.Set();
                    }
                };
                foreach (TileRequest tile in tiles)
                {
                    DumpTile(tile);
                    engine.RequestRender(tile);
                }
                bool signalled = done.WaitOne(8000);
                Check(signalled && received == total, "async tiles complete", received + "/" + total);
                Check(errors.Count == 0, "async tiles valid", string.Join(";", errors.ToArray()));
                done.Close();
            }

            if (mode == "rendernow" || mode == "both")
            {
                Console.WriteLine("render   RenderNow (sync)");
                System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
                List<TileResult> results = engine.RenderNow(tiles, 8000);
                clock.Stop();
                Check(results.Count == tiles.Count, "sync tiles count", results.Count + "/" + tiles.Count);
                Console.WriteLine("         elapsed " + clock.ElapsedMilliseconds + " ms");

                // 取样：瓦片不应该是全白或全黑
                if (results.Count > 0 && results[0].Bitmap != null)
                {
                    Bitmap bmp = results[0].Bitmap;
                    int distinct = 0;
                    Color last = Color.Empty;
                    for (int y = 0; y < Math.Min(bmp.Height, 64); y += 4)
                    {
                        for (int x = 0; x < Math.Min(bmp.Width, 64); x += 4)
                        {
                            Color c = bmp.GetPixel(x, y);
                            if (c != last) { distinct++; last = c; }
                        }
                    }
                    Check(distinct > 1, "tile has content", distinct + " color changes");
                }
                if (results.Count > 0 && results[0].Bitmap != null)
                {
                    string shot = Path.Combine(Path.GetTempPath(), "litereader-tile.png");
                    results[0].Bitmap.Save(shot, System.Drawing.Imaging.ImageFormat.Png);
                    Console.WriteLine("         tile saved " + shot);
                }
                foreach (TileResult result in results)
                {
                    if (result.Bitmap == null) continue;
                    result.Bitmap.Dispose();
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("EXCEPTION " + ex);
            _failures++;
        }
        finally
        {
            engine.Dispose();
        }

        Console.WriteLine(_failures == 0 ? "RESULT PASS" : "RESULT FAIL (" + _failures + ")");
        return _failures == 0 ? 0 : 1;
    }
}
