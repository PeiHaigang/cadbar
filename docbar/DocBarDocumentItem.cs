using System;
using System.Drawing;
using System.IO;
using Autodesk.AutoCAD.ApplicationServices;

namespace hydocbar
{
    public sealed class DocBarDocumentItem : IDisposable
    {
        public Document Document { get; private set; }
        public string DisplayText { get; private set; }
        public Bitmap Thumbnail { get; private set; }
        public int ImageIndex { get; set; }

        public DocBarDocumentItem(Document document)
        {
            Document = document;
            ImageIndex = -1;
        }

        public void Refresh()
        {
            if (Document == null) return;

            // Dispose old thumbnail before creating new one
            if (Thumbnail != null)
            {
                try { Thumbnail.Dispose(); } catch { }
                Thumbnail = null;
            }

            string fileName = Document.Name;
            string shortName = string.IsNullOrEmpty(fileName) ? "<未命名>" : Path.GetFileName(fileName);
            string layoutLabel = GetLayoutLabel();
            DisplayText = string.Format("{0}\n[{1}]", shortName, layoutLabel);
            
            // Get thumbnail - don't let exceptions prevent document from being added
            try
            {
                Thumbnail = GetThumbnail();
            }
            catch
            {
                Thumbnail = null; // Will use default thumbnail
            }
        }

        public bool MatchesFilter(string filter)
        {
            if (string.IsNullOrEmpty(filter)) return true;
            return DisplayText != null && DisplayText.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private string GetLayoutLabel()
        {
            try { return Document.Database.TileMode ? "Model" : "Layout"; }
            catch { return "Layout"; }
        }

        private Bitmap GetThumbnail()
        {
            try
            {
                Bitmap source = Document.Database.ThumbnailBitmap;
                if (source == null) return null;
                return ScaleBitmap(source, new Size(64, 64));
            }
            catch { return null; }
        }

        private static Bitmap ScaleBitmap(Bitmap source, Size targetSize)
        {
            Bitmap result = new Bitmap(targetSize.Width, targetSize.Height);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.Clear(Color.Black);
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(source, new Rectangle(Point.Empty, targetSize));
            }
            return result;
        }

        public void Dispose() { Dispose(true); GC.SuppressFinalize(this); }

        private void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (Thumbnail != null)
                {
                    try { Thumbnail.Dispose(); } catch { }
                    Thumbnail = null;
                }
            }
        }

        ~DocBarDocumentItem() { Dispose(false); }
    }
}
