using System;
using System.Drawing;
using System.Windows.Forms;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Windows;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace hydocbar
{
    public sealed class DocBarPalette : IDisposable
    {
        private readonly PaletteSet _paletteSet;
        private readonly DocBarControl _control;
        private readonly ContextMenuStrip _settingsMenu;
        private bool _isDisposed;
        private DockSides _currentDockSide = DockSides.Left;
        private ToolStripMenuItem _menuLeft, _menuTop, _menuRight;

        public DocBarPalette()
        {
            int defaultWidth = CalculateDefaultWidth();

            _paletteSet = new PaletteSet("海跃DocBar", new Guid("4FA6DAD3-5F7F-45D7-8C73-7F1E3A0D1C1E"))
            {
                Style = PaletteSetStyles.ShowAutoHideButton | PaletteSetStyles.ShowCloseButton | PaletteSetStyles.ShowPropertiesMenu,
                MinimumSize = new Size(100, 200)
            };
            _paletteSet.DockEnabled = DockSides.Left | DockSides.Right | DockSides.Top | DockSides.Bottom;
            _paletteSet.KeepFocus = false;
            _paletteSet.Size = new Size(defaultWidth, Screen.PrimaryScreen.WorkingArea.Height);

            _settingsMenu = new ContextMenuStrip();
            _menuLeft = new ToolStripMenuItem("显示在左侧");
            _menuLeft.Click += OnDockLeft;
            _menuLeft.Checked = true;
            _menuTop = new ToolStripMenuItem("显示在上侧");
            _menuTop.Click += OnDockTop;
            _menuRight = new ToolStripMenuItem("显示在右侧");
            _menuRight.Click += OnDockRight;
            _settingsMenu.Items.Add(_menuLeft);
            _settingsMenu.Items.Add(_menuTop);
            _settingsMenu.Items.Add(_menuRight);
            _settingsMenu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem menuWidth = new ToolStripMenuItem("调整宽度...");
            menuWidth.Click += OnAdjustWidth;
            _settingsMenu.Items.Add(menuWidth);

            _control = new DocBarControl();
            _paletteSet.Add("Documents", _control);
        }

        private int CalculateDefaultWidth()
        {
            int screenWidth = Screen.PrimaryScreen.WorkingArea.Width;
            return Math.Max(100, screenWidth / 3);
        }

        private void OnDockLeft(object sender, EventArgs e)
        {
            SetDockSide(DockSides.Left);
            UpdateMenuChecks();
        }

        private void OnDockTop(object sender, EventArgs e)
        {
            SetDockSide(DockSides.Top);
            UpdateMenuChecks();
        }

        private void OnDockRight(object sender, EventArgs e)
        {
            SetDockSide(DockSides.Right);
            UpdateMenuChecks();
        }

        private void SetDockSide(DockSides side)
        {
            _currentDockSide = side;
            _paletteSet.DockEnabled = side;

            if (side == DockSides.Top || side == DockSides.Bottom)
            {
                _paletteSet.Size = new Size(Screen.PrimaryScreen.WorkingArea.Width, 150);
                _paletteSet.MinimumSize = new Size(200, 100);
            }
            else
            {
                int width = CalculateDefaultWidth();
                _paletteSet.Size = new Size(width, Screen.PrimaryScreen.WorkingArea.Height);
                _paletteSet.MinimumSize = new Size(100, 200);
            }

            _paletteSet.Visible = false;
            _paletteSet.Visible = true;
        }

        private void UpdateMenuChecks()
        {
            if (_menuLeft != null) _menuLeft.Checked = (_currentDockSide == DockSides.Left);
            if (_menuTop != null) _menuTop.Checked = (_currentDockSide == DockSides.Top);
            if (_menuRight != null) _menuRight.Checked = (_currentDockSide == DockSides.Right);
        }

        private void OnAdjustWidth(object sender, EventArgs e)
        {
            _paletteSet.Visible = true;
        }

        public void Show()
        {
            if (_isDisposed) return;
            _paletteSet.Visible = true;
        }

        public void RefreshDocuments(DocumentCollection documents)
        {
            if (_isDisposed || _control == null) return;
            try
            {
                if (_control.InvokeRequired)
                {
                    _control.Invoke(new Action(() => RefreshDocumentsInternal(documents)));
                }
                else
                {
                    RefreshDocumentsInternal(documents);
                }
            }
            catch (System.Exception ex)
            {
                Logger.Log("Palette RefreshDocuments 错误: " + ex.Message);
            }
        }

        private void RefreshDocumentsInternal(DocumentCollection documents)
        {
            if (_isDisposed || _control == null) return;

            Logger.Log(string.Format("Palette 刷新: {0} 个文档", documents.Count));

            // Log all document names
            foreach (Document doc in documents)
            {
                Logger.Log(string.Format("  文档: {0}", doc.Name));
            }

            _control.SetDocuments(documents);
        }
        public void RefreshDocument(Document document)
        {
            if (_isDisposed || _control == null) return;
            _control.RefreshDocument(document);
        }

        public void AddDocument(Document document)
        {
            if (_isDisposed || _control == null || document == null) return;
            _control.AddDocument(document);
        }

        public void RemoveDocument(Document document)
        {
            if (_isDisposed || _control == null || document == null) return;
            _control.RemoveDocument(document);
        }

        public void SetActiveDocument(Document document)
        {
            if (_isDisposed) return;
            _control.SetActiveDocument(document);
        }

        public void BeginInvoke(Action action)
        {
            if (_isDisposed || _control == null) return;
            _control.BeginInvoke(action);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private void Dispose(bool disposing)
        {
            if (_isDisposed) return;
            if (disposing)
            {
                if (_settingsMenu != null) try { _settingsMenu.Dispose(); } catch { }
                if (_control != null) _control.Dispose();
                if (_paletteSet != null) try { _paletteSet.Visible = false; _paletteSet.Dispose(); } catch { }
            }
            _isDisposed = true;
        }

        ~DocBarPalette() { Dispose(false); }
    }
}
