using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Autodesk.AutoCAD.ApplicationServices;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace hydocbar
{
    public sealed class DocBarControl : UserControl
    {
        private readonly Panel _mainPanel;
        private readonly TextBox _searchBox;
        private readonly ContextMenuStrip _contextMenu;
        private readonly Dictionary<Document, DocBarDocumentItem> _items;
        private readonly List<DocBarDocumentItem> _orderedItems;
        private readonly Dictionary<Document, DocBarCard> _cards;
        private readonly object _syncLock = new object();
        private readonly Image _defaultThumbnail;
        private Document _activeDocument;
        private bool _isDisposed;
        private const int CardHeight = 112;

        public DocBarControl()
        {
            _items = new Dictionary<Document, DocBarDocumentItem>();
            _orderedItems = new List<DocBarDocumentItem>();
            _cards = new Dictionary<Document, DocBarCard>();

            _defaultThumbnail = new Bitmap(64, 64);
            using (Graphics g = Graphics.FromImage(_defaultThumbnail))
            {
                g.Clear(Color.FromArgb(40, 40, 40));
                using (Pen pen = new Pen(Color.Gray))
                    g.DrawRectangle(pen, 2, 2, 60, 60);
            }

            _searchBox = new TextBox { Dock = DockStyle.Top, Visible = false, Height = 18 };
            _searchBox.TextChanged += OnSearchTextChanged;

            // Main panel with auto-scroll
            _mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.FromArgb(240, 240, 240)
            };

            _contextMenu = new ContextMenuStrip();
            _contextMenu.Items.Add("关闭", null, OnCloseDocument);
            _contextMenu.Items.Add("定位到文件夹", null, OnOpenFolder);
            _contextMenu.Items.Add("复制路径", null, OnCopyPath);

            Controls.Add(_mainPanel);
            Controls.Add(_searchBox);
        }

        public void SetDocuments(DocumentCollection documents)
        {
            if (_isDisposed || documents == null) return;

            Logger.Log(string.Format("DocBarControl.SetDocuments: 收到 {0} 个文档", documents.Count));

            SafeInvoke(delegate
            {
                lock (_syncLock)
                {
                    Logger.Log(string.Format("  清空现有数据: _items={0}, _orderedItems={1}", _items.Count, _orderedItems.Count));

                    _items.Clear();
                    _orderedItems.Clear();

                    foreach (Document doc in documents)
                    {
                        DocBarDocumentItem item = CreateItem(doc);
                        _items[doc] = item;
                        _orderedItems.Add(item);
                        Logger.Log(string.Format("  添加项目: {0}", doc.Name));
                    }

                    _activeDocument = documents.MdiActiveDocument;
                    Logger.Log(string.Format("  活动文档: {0}", _activeDocument != null ? _activeDocument.Name : "null"));

                    Logger.Log(string.Format("  _orderedItems.Count={0}, 调用 ApplyFilter", _orderedItems.Count));
                    ApplyFilter();
                }
            });
        }

        public void RefreshDocument(Document document)
        {
            if (_isDisposed || document == null) return;

            SafeInvoke(delegate
            {
                lock (_syncLock)
                {
                    DocBarDocumentItem item;
                    if (!_items.TryGetValue(document, out item)) return;
                    item.Refresh();
                    _mainPanel.Invalidate();
                }
            });
        }

        public void AddDocument(Document document)
        {
            if (_isDisposed || document == null) return;

            SafeInvoke(delegate
            {
                lock (_syncLock)
                {
                    if (_items.ContainsKey(document)) return;

                    DocBarDocumentItem item = CreateItem(document);
                    _items[document] = item;
                    _orderedItems.Add(item);

                    _activeDocument = AcadApp.DocumentManager.MdiActiveDocument;
                    ApplyFilter();
                }
            });
        }

        public void RemoveDocument(Document document)
        {
            if (_isDisposed || document == null) return;

            SafeInvoke(delegate
            {
                lock (_syncLock)
                {
                    if (!_items.ContainsKey(document)) return;

                    if (_cards.ContainsKey(document))
                    {
                        try { _cards[document].Dispose(); } catch { }
                        _cards.Remove(document);
                    }

                    _orderedItems.Remove(_items[document]);
                    _items.Remove(document);

                    _activeDocument = AcadApp.DocumentManager.MdiActiveDocument;
                    ApplyFilter();
                }
            });
        }

        public void SetActiveDocument(Document document)
        {
            if (_isDisposed) return;

            SafeInvoke(delegate
            {
                lock (_syncLock)
                {
                    _activeDocument = document;
                    ApplyFilter();
                }
            });
        }

        private void OnSearchTextChanged(object sender, EventArgs e) { ApplyFilter(); }

        private void ApplyFilter()
        {
            if (_isDisposed) return;

            string filter = _searchBox.Text;

            Logger.Log(string.Format("ApplyFilter: _orderedItems 有 {0} 个项目", _orderedItems.Count));

            _mainPanel.SuspendLayout();

            foreach (var kvp in _cards) try { kvp.Value.Dispose(); } catch { }
            _cards.Clear();
            _mainPanel.Controls.Clear();

            int panelWidth = _mainPanel.ClientSize.Width;
            int x = 5;
            int y = 5;
            int cardHeight = CardHeight - 4;
            int cardWidth = Math.Max(panelWidth - 10, 80);

            Logger.Log(string.Format("ApplyFilter: panel size={0}x{1}, AutoScroll={2}, 手动定位模式", 
                panelWidth, _mainPanel.ClientSize.Height, _mainPanel.AutoScroll));
            // Use manual positioning for precise control
            foreach (DocBarDocumentItem item in _orderedItems)
            {
                if (!item.MatchesFilter(filter)) continue;

                DocBarCard card = new DocBarCard(item, _defaultThumbnail, _contextMenu, ActivateDocument);
                card.SetActive(item.Document == _activeDocument);
                card.Dock = DockStyle.None;
                card.Location = new Point(x, y);
                card.Size = new Size(cardWidth, cardHeight);
                card.Visible = true;
                card.Margin = Padding.Empty;  // Force clear margin
                _cards[item.Document] = card;
                _mainPanel.Controls.Add(card);

                y += cardHeight;

                Logger.Log(string.Format("  添加卡片: {0}, location=({1},{2}), size={3}x{4}, visible={5}",
                    item.DisplayText, card.Location.X, card.Location.Y, card.Size.Width, card.Size.Height, card.Visible));
            }

            // Update panel scroll area
            _mainPanel.AutoScrollMinSize = new Size(panelWidth, Math.Max(y + 10, _mainPanel.ClientSize.Height));

            _mainPanel.ResumeLayout();
            _mainPanel.Invalidate();
            _mainPanel.Update();
            this.Invalidate();
            this.Update();

            // Log final state
            Logger.Log(string.Format("ApplyFilter 完成: 共 {0} 个卡片", _mainPanel.Controls.Count));
            for (int i = 0; i < Math.Min(3, _mainPanel.Controls.Count); i++)
            {
                Control ctrl = _mainPanel.Controls[i];
                Logger.Log(string.Format("  卡片 #{0}: name={1}, visible={2}, location={3}, size={4}",
                    i, ctrl.Name, ctrl.Visible, ctrl.Location, ctrl.Size));
            }
            Logger.Log(string.Format("  panel={0}x{1}, AutoScrollMinSize={2}x{3}",
                _mainPanel.ClientSize.Width, _mainPanel.ClientSize.Height,
                _mainPanel.AutoScrollMinSize.Width, _mainPanel.AutoScrollMinSize.Height));
        }

        private void ActivateDocument(DocBarDocumentItem item)
        {
            if (_isDisposed || item == null || item.Document == null) return;
            try { AcadApp.DocumentManager.MdiActiveDocument = item.Document; }
            catch { }
        }

        private void OnCloseDocument(object sender, EventArgs e)
        {
            DocBarDocumentItem item = GetContextDocumentItem();
            if (_isDisposed || item == null || item.Document == null) return;
            try { item.Document.CloseAndDiscard(); }
            catch { }
        }

        private void OnOpenFolder(object sender, EventArgs e)
        {
            DocBarDocumentItem item = GetContextDocumentItem();
            if (_isDisposed || item == null) return;
            string path = item.Document != null ? item.Document.Name : null;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            try { System.Diagnostics.Process.Start("explorer.exe", string.Format("/select,\"{0}\"", path)); }
            catch { }
        }

        private void OnCopyPath(object sender, EventArgs e)
        {
            DocBarDocumentItem item = GetContextDocumentItem();
            if (_isDisposed || item == null || item.Document == null) return;
            try { Clipboard.SetText(item.Document.Name); }
            catch { }
        }

        private DocBarDocumentItem GetContextDocumentItem()
        {
            DocBarCard card = _contextMenu.SourceControl as DocBarCard;
            return card != null ? card.Item : null;
        }

        private DocBarDocumentItem CreateItem(Document document)
        {
            DocBarDocumentItem item = new DocBarDocumentItem(document);
            try
            {
                item.Refresh();
            }
            catch
            {
                // If refresh fails, item will still be created with default thumbnail
            }
            return item;
        }

        private void SafeInvoke(MethodInvoker action)
        {
            if (_isDisposed || IsDisposed) return;
            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke(action);
                }
                else
                {
                    action();
                }
            }
            catch (Exception ex)
            {
                Logger.Log("SafeInvoke 错误: " + ex.Message);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (_isDisposed) return;
            if (disposing)
            {
                _isDisposed = true;
                lock (_syncLock)
                {
                    foreach (var kvp in _cards) try { kvp.Value.Dispose(); } catch { }
                    _cards.Clear();
                    foreach (var item in _orderedItems) try { item.Dispose(); } catch { }
                    _orderedItems.Clear();
                    _items.Clear();
                    if (_defaultThumbnail != null) try { _defaultThumbnail.Dispose(); } catch { }
                    if (_contextMenu != null) try { _contextMenu.Dispose(); } catch { }
                    if (_mainPanel != null) try { _mainPanel.Dispose(); } catch { }
                    if (_searchBox != null) try { _searchBox.Dispose(); } catch { }
                }
            }
            base.Dispose(disposing);
        }

        public new void Dispose() { Dispose(true); GC.SuppressFinalize(this); }
        ~DocBarControl() { Dispose(false); }
    }
}
