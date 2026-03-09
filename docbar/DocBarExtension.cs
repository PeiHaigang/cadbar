using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace hydocbar
{
    // Simple file logger
    internal static class Logger
    {
        private static readonly string LogFilePath;
        private static readonly object LockObj = new object();

        static Logger()
        {
            string docBarPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string logDir = Path.Combine(docBarPath, "海跃DocBar");
            try
            {
                if (!Directory.Exists(logDir))
                    Directory.CreateDirectory(logDir);
                LogFilePath = Path.Combine(logDir, "hydocbar.log");
            }
            catch
            {
                LogFilePath = Path.Combine(Path.GetTempPath(), "hydocbar.log");
            }
        }

        public static void Log(string message)
        {
            try
            {
                lock (LockObj)
                {
                    string logEntry = string.Format("[{0}] {1}", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), message);
                    File.AppendAllText(LogFilePath, logEntry + Environment.NewLine);
                    System.Diagnostics.Debug.WriteLine(logEntry);
                }
            }
            catch { }
        }

        public static string GetLogPath()
        {
            return LogFilePath;
        }

        public static void LogError(string message, System.Exception ex)
        {
            Log(string.Format("ERROR: {0} - {1}", message, ex != null ? ex.Message : ""));
            if (ex != null && ex.StackTrace != null)
                Log("StackTrace: " + ex.StackTrace);
        }
    }

    public sealed class DocBarExtension : IExtensionApplication
    {
        private static DocBarPalette _palette;  // 改为静态，所有实例共享
        private bool _isDisposed;
        private bool _autoShow;
        private static int _instanceCount = 0;

        public DocBarExtension() 
        { 
            _instanceCount++;
            Logger.Log(string.Format("DocBarExtension 构造函数, 实例 #{0}, _palette={1}", 
                _instanceCount, _palette != null ? "已存在" : "null"));
        }
        public void Initialize()
        {
            HookDocumentEvents();
            Logger.Log("===== 海跃DocBar 插件加载 =====");
            Logger.Log("【最终版本】3.2 - 使用静态Palette解决多实例问题");
            Logger.Log("关键修复: _palette 改为静态变量，所有实例共享");
            Logger.Log("Initialize 完成");
        }
        public void Terminate()
        {
            _isDisposed = true;
            UnhookDocumentEvents();
            if (_palette != null)
            {
                _palette.Dispose();
                _palette = null;
            }
            Logger.Log("===== 海跃DocBar 插件卸载 =====");
        }

        [CommandMethod("DOCBAR")]
        public void ShowDocBar()
        {
            if (_isDisposed) return;

            Logger.Log("DOCBAR 命令执行");
            EnsurePalette();
            _palette.Show();
            
            RefreshDocuments();
            Logger.Log("侧边栏已显示");
        }

        [CommandMethod("DOCBARNEXT")]
        public void ActivateNextDocument()
        {
            if (_isDisposed) return;
            DocumentCollection documents = AcadApp.DocumentManager;
            if (documents.Count < 2) return;

            List<Document> ordered = GetOrderedDocuments(documents);
            int currentIndex = ordered.IndexOf(documents.MdiActiveDocument);
            int nextIndex = (currentIndex + 1) % ordered.Count;
            documents.MdiActiveDocument = ordered[nextIndex];
        }

        [CommandMethod("DOCBARPREV")]
        public void ActivatePreviousDocument()
        {
            if (_isDisposed) return;
            DocumentCollection documents = AcadApp.DocumentManager;
            if (documents.Count < 2) return;

            List<Document> ordered = GetOrderedDocuments(documents);
            int currentIndex = ordered.IndexOf(documents.MdiActiveDocument);
            int prevIndex = (currentIndex - 1 + ordered.Count) % ordered.Count;
            documents.MdiActiveDocument = ordered[prevIndex];
        }

        [CommandMethod("DOCBARREFRESH")]
        public void RefreshDocBar()
        {
            Logger.Log("DOCBARREFRESH 命令执行");
            RefreshDocuments();
        }

        [CommandMethod("DOCBARDEBUG")]
        public void DebugDocBar()
        {
            try
            {
                DocumentCollection documents = AcadApp.DocumentManager;
                string msg = string.Format("DEBUG: 当前有 {0} 个文档", documents.Count);
                Logger.Log(msg);
                
                if (_palette != null)
                {
                    _palette.RefreshDocuments(documents);
                    Logger.Log("DEBUG: 已刷新");
                }
                else
                {
                    Logger.Log("DEBUG: palette 为空");
                }
                
                AcadApp.ShowAlertDialog(msg + "\n\n日志文件: " + Logger.GetLogPath());
            }
            catch (System.Exception ex)
            {
                Logger.LogError("DEBUG 错误", ex);
            }
        }

        [CommandMethod("DOCBARAUTO")]
        public void ToggleAutoShow()
        {
            _autoShow = !_autoShow;
            Logger.Log("自动显示: " + (_autoShow ? "开启" : "关闭"));
        }

        [CommandMethod("DOCBARLOG")]
        public void OpenLogFile()
        {
            try
            {
                string path = Logger.GetLogPath();
                if (File.Exists(path))
                    System.Diagnostics.Process.Start("notepad.exe", path);
                else
                    AcadApp.ShowAlertDialog("日志文件不存在: " + path);
            }
            catch (System.Exception ex)
            {
                Logger.LogError("打开日志文件错误", ex);
            }
        }

        [CommandMethod("DOCBARVERSION")]
        public void ShowVersion()
        {
            AcadApp.ShowAlertDialog(string.Format("海跃DocBar 版本: 2.0 (手动定位模式)\n编译时间: 2026-03-08 21:03\nDLL 大小: 25KB"));
        }

        [CommandMethod("DOCBARTEST")]
        public void TestUI()
        {
            if (_palette == null)
            {
                AcadApp.ShowAlertDialog("Palette 未创建，请先执行 DOCBAR 命令");
                return;
            }

            Logger.Log("=== DOCBARTEST 开始 ===");
            _palette.BeginInvoke(new Action(() =>
            {
                try
                {
                    DocumentCollection docs = AcadApp.DocumentManager;
                    Logger.Log(string.Format("当前文档数: {0}", docs.Count));
                    foreach (Document doc in docs)
                    {
                        Logger.Log(string.Format("  文档: {0}", doc.Name));
                    }
                    _palette.RefreshDocuments(docs);
                    Logger.Log("=== DOCBARTEST 结束 ===");
                }
                catch (System.Exception ex)
                {
                    Logger.LogError("DOCBARTEST 错误", ex);
                }
            }));
        }
        

        private void EnsurePalette()
        {
            if (_palette == null)
            {
                Logger.Log("创建 Palette");
                _palette = new DocBarPalette();
            }
        }

        private void HookDocumentEvents()
        {
            try
            {
                DocumentCollection documents = AcadApp.DocumentManager;
                documents.DocumentCreated += OnDocumentCreated;
                documents.DocumentToBeDestroyed += OnDocumentToBeDestroyed;
                documents.DocumentActivated += OnDocumentActivated;
                Logger.Log("事件已挂钩");
            }
            catch (System.Exception ex)
            {
                Logger.LogError("挂钩事件错误", ex);
            }
        }

        private void UnhookDocumentEvents()
        {
            try
            {
                DocumentCollection documents = AcadApp.DocumentManager;
                documents.DocumentCreated -= OnDocumentCreated;
                documents.DocumentToBeDestroyed -= OnDocumentToBeDestroyed;
                documents.DocumentActivated -= OnDocumentActivated;
            }
            catch { }
        }

        private void OnDocumentCreated(object sender, DocumentCollectionEventArgs e)
        {
            if (_isDisposed) return;

            string docName = e.Document != null ? e.Document.Name : "unknown";
            Logger.Log(string.Format("事件: 文档已创建 - {0}", docName));
            Logger.Log(string.Format("  当前文档总数: {0}", AcadApp.DocumentManager.Count));

            // Only refresh if palette exists (don't auto-create) 【版本2.3】

            if (_palette != null)
            {
                Logger.Log("触发刷新 - DocumentCreated【新版本】");
                try
                {
                    DocumentCollection docs = AcadApp.DocumentManager;
                    Logger.Log(string.Format("  准备刷新 {0} 个文档", docs.Count));

                    _palette.BeginInvoke(new Action(() =>
                    {
                        if (_isDisposed || _palette == null) return;
                        Logger.Log(string.Format("执行刷新 - BeginInvoke callback, {0} 个文档", docs.Count));
                        _palette.RefreshDocuments(docs);
                    }));
                }
                catch (System.Exception ex)
                {
                    Logger.LogError("OnDocumentCreated 错误", ex);
                }

                if (_autoShow)
                {
                    _palette.Show();
                }
            }
            else
            {
                Logger.Log("Palette 不存在，跳过自动刷新【新版本】");
            }
        }

        private void OnDocumentToBeDestroyed(object sender, DocumentCollectionEventArgs e)
        {
            if (_isDisposed) return;

            string docName = e.Document != null ? e.Document.Name : "unknown";
            Logger.Log(string.Format("事件: 文档即将关闭 - {0}", docName));
            Logger.Log(string.Format("  当前文档总数: {0}", AcadApp.DocumentManager.Count));

            // Only refresh if palette exists (don't auto-create)

            if (_palette != null)
            {
                Logger.Log("触发刷新 - DocumentToBeDestroyed");
                try
                {
                    // Pass actual current documents, not rely on DocumentManager
                    DocumentCollection docs = AcadApp.DocumentManager;
                    Logger.Log(string.Format("  准备刷新 {0} 个文档", docs.Count));

                    _palette.BeginInvoke(new Action(() =>
                    {
                        if (_isDisposed || _palette == null) return;
                        Logger.Log(string.Format("执行刷新 - BeginInvoke callback, {0} 个文档", docs.Count));
                        _palette.RefreshDocuments(docs);
                    }));
                }
                catch (System.Exception ex)
                {
                    Logger.LogError("OnDocumentToBeDestroyed 错误", ex);
                }
            }
        }

        private void OnDocumentActivated(object sender, DocumentCollectionEventArgs e)
        {
            if (_isDisposed) return;
            
            Logger.Log("事件: 文档已激活");

            // Only update active document, don't auto-create palette
            RefreshDocuments();
        }

        private void RefreshDocuments()
        {
            if (_isDisposed) return;

            try
            {
                if (_palette != null)
                {
                    int count = AcadApp.DocumentManager.Count;
                    Logger.Log(string.Format("RefreshDocuments: {0} 个文档", count));
                    _palette.RefreshDocuments(AcadApp.DocumentManager);
                }
                else
                {
                    Logger.Log("RefreshDocuments: palette 为空");
                }
            }
            catch (System.Exception ex)
            {
                Logger.LogError("刷新错误", ex);
            }
        }

        private static List<Document> GetOrderedDocuments(DocumentCollection documents)
        {
            List<Document> ordered = new List<Document>();
            foreach (Document doc in documents) ordered.Add(doc);
            return ordered;
        }
    }
}
