using System;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using UnityEngine;

namespace BuildTool.Editor
{
    internal static class ClipboardUtil
    {
        /// <summary>
        /// Best-effort: put PNG bytes as an image into system clipboard (Windows).
        /// Uses reflection to avoid hard dependency on System.Windows.Forms / System.Drawing on non-Windows.
        /// </summary>
        internal static bool TrySetImagePng(byte[] pngBytes, out string error)
        {
            error = string.Empty;
            if (pngBytes == null || pngBytes.Length == 0)
            {
                error = "PNG 数据为空。";
                return false;
            }

            try
            {
                // macOS support via osascript.
                if (Application.platform == RuntimePlatform.OSXEditor)
                    return TrySetImagePngMac(pngBytes, out error);

                // Windows support via WinForms Clipboard.
                if (Application.platform != RuntimePlatform.WindowsEditor)
                {
                    error = "当前平台不支持复制图片到系统剪贴板（仅 Windows/macOS Editor）。";
                    return false;
                }

                // Load assemblies by name (Unity Editor usually has them on Windows).
                var drawingAsm = LoadAssembly("System.Drawing") ?? LoadAssembly("System.Drawing.Common");
                var winFormsAsm = LoadAssembly("System.Windows.Forms");
                if (drawingAsm == null || winFormsAsm == null)
                {
                    error = "缺少 System.Drawing / System.Windows.Forms，无法复制图片到剪贴板。";
                    return false;
                }

                var bitmapType = drawingAsm.GetType("System.Drawing.Bitmap", throwOnError: false);
                var clipboardType = winFormsAsm.GetType("System.Windows.Forms.Clipboard", throwOnError: false);
                if (bitmapType == null || clipboardType == null)
                {
                    error = "未找到 Clipboard/Bitmap 类型，无法复制图片到剪贴板。";
                    return false;
                }

                using (var ms = new MemoryStream(pngBytes))
                {
                    // var bmp = new Bitmap(ms);
                    var bmp = Activator.CreateInstance(bitmapType, ms);
                    try
                    {
                        // Clipboard.SetImage(Image image)
                        var setImage = clipboardType.GetMethod("SetImage", BindingFlags.Public | BindingFlags.Static);
                        if (setImage == null)
                        {
                            error = "Clipboard.SetImage 不存在。";
                            return false;
                        }

                        setImage.Invoke(null, new[] { bmp });
                        return true;
                    }
                    finally
                    {
                        // dispose bitmap if it implements IDisposable
                        if (bmp is IDisposable d) d.Dispose();
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static bool TrySetImagePngMac(byte[] pngBytes, out string error)
        {
            error = string.Empty;
            try
            {
                var temp = Path.Combine(Path.GetTempPath(), $"buildtool_qr_{Guid.NewGuid():N}.png");
                File.WriteAllBytes(temp, pngBytes);

                // AppleScript:
                // set the clipboard to (read (POSIX file "/path/to/file.png") as «class PNGf»)
                var escaped = temp.Replace("\\", "\\\\").Replace("\"", "\\\"");
                var script = $"set the clipboard to (read (POSIX file \\\"{escaped}\\\") as «class PNGf»)";

                var psi = new ProcessStartInfo
                {
                    FileName = "/usr/bin/osascript",
                    Arguments = $"-e \"{script}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (var p = Process.Start(psi))
                {
                    if (p == null)
                    {
                        error = "启动 osascript 失败。";
                        return false;
                    }
                    var stdout = p.StandardOutput.ReadToEnd();
                    var stderr = p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    if (p.ExitCode != 0)
                    {
                        error = $"osascript failed (exit={p.ExitCode}). {stderr} {stdout}";
                        return false;
                    }
                }

                try { File.Delete(temp); } catch { /* ignore */ }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static Assembly LoadAssembly(string name)
        {
            try
            {
                return Assembly.Load(name);
            }
            catch
            {
                return null;
            }
        }
    }
}

