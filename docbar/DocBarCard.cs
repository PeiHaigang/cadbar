using System;
using System.Drawing;
using System.Windows.Forms;

namespace hydocbar
{
    public sealed class DocBarCard : Panel
    {
        private readonly PictureBox _thumbnail;
        private readonly Label _title;
        private readonly Image _defaultThumbnail;
        private readonly Action<DocBarDocumentItem> _activate;

        public DocBarDocumentItem Item { get; private set; }

        public DocBarCard(DocBarDocumentItem item, Image defaultThumbnail, ContextMenuStrip menu, Action<DocBarDocumentItem> activate)
        {
            Item = item;
            _defaultThumbnail = defaultThumbnail;
            _activate = activate;

            BorderStyle = BorderStyle.FixedSingle;
            Margin = Padding.Empty;  // Clear margin to avoid spacing issues
            Padding = new Padding(4);
            Height = 112;
            BackColor = SystemColors.Window;

            _thumbnail = new PictureBox
            {
                Location = new Point(4, 4),
                Size = new Size(64, 64),
                SizeMode = PictureBoxSizeMode.Zoom
            };

            _title = new Label
            {
                Location = new Point(4, 72),
                Height = 32,
                AutoSize = false,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleCenter
            };

            Controls.Add(_thumbnail);
            Controls.Add(_title);
            ContextMenuStrip = menu;
            _thumbnail.ContextMenuStrip = menu;
            _title.ContextMenuStrip = menu;

            Click += OnActivate;
            _thumbnail.Click += OnActivate;
            _title.Click += OnActivate;

            UpdateContent();
        }

        public void SetActive(bool active)
        {
            BackColor = active ? Color.FromArgb(220, 235, 252) : SystemColors.Window;
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_title != null) _title.Width = Width - 8;
        }

        private void UpdateContent()
        {
            if (Item == null)
            {
                _thumbnail.Image = _defaultThumbnail;
                _title.Text = string.Empty;
                return;
            }
            _thumbnail.Image = Item.Thumbnail ?? _defaultThumbnail;
            _title.Text = Item.DisplayText;
        }

        private void OnActivate(object sender, EventArgs e)
        {
            if (_activate != null) _activate(Item);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    if (_thumbnail != null) { _thumbnail.Image = null; _thumbnail.Dispose(); }
                    if (_title != null) _title.Dispose();
                }
                catch { }
            }
            base.Dispose(disposing);
        }

        public new void Dispose() { Dispose(true); GC.SuppressFinalize(this); }
        ~DocBarCard() { Dispose(false); }
    }
}
