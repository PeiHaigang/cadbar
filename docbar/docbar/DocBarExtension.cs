using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace hydocbar
{
    public sealed class DocBarExtension : IExtensionApplication
    {
        private DocBarPalette _palette;
        private bool _isDisposed;
        private List<Document> _cachedDocuments;
        private const int REFRESH_INTERVAL_MS = 1000;

        public DocBarExtension() { }

        public void Initialize()
        {
            // Initialize cache on startup
            try
            {
                _cachedDocuments = GetOrderedDocuments(AcadApp.DocumentManager);
            }
            catch { _cachedDocuments = new List<Document>(); }

            HookDocumentEvents();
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
            _cachedDocuments.Clear();
        }

        [CommandMethod("DOCBAR")]
        public void ShowDocBar()
        {
            if (_isDisposed) return;

            // Initialize cache and show
            _cachedDocuments = GetOrderedDocuments(AcadApp.DocumentManager);

            // Rehook events when showing docbar to ensure they're active
            HookDocumentEvents();

            EnsurePalette();
            _palette.Show();

            // Force refresh immediately
            RefreshDocuments();

            // Also schedule delayed refresh to catch documents that open shortly after
            System.Threading.Timer timer = null;
            timer = new System.Threading.Timer(state =>
            {
                RefreshDocuments();
                if (timer != null) timer.Dispose();
            }, null, 500, System.Threading.Timeout.Infinite);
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
            RefreshDocuments();
        }

        public void UpdateDocument(Document document)
        {
            if (_isDisposed) return;

            // Add or update document in cache
            if (_cachedDocuments != null && document != null && !_cachedDocuments.Contains(document))
            {
                _cachedDocuments.Add(document);
            }

            if (_palette != null)
            {
                _palette.RefreshDocument(document);
            }
        }

        public void AddDocument(Document document)
        {
            if (_isDisposed) return;

            // Add to cache and refresh
            if (_cachedDocuments != null && document != null && !_cachedDocuments.Contains(document))
            {
                _cachedDocuments.Add(document);
            }

            if (_palette != null)
            {
                _palette.RefreshDocuments(AcadApp.DocumentManager);
            }
        }

        public void RemoveDocument(Document document)
        {
            if (_isDisposed) return;

            // Remove from cache and refresh
            if (_cachedDocuments != null && document != null)
            {
                _cachedDocuments.Remove(document);
            }

            if (_palette != null)
            {
                _palette.RefreshDocuments(AcadApp.DocumentManager);
            }
        }

        private void EnsurePalette()
        {
            if (_palette == null) _palette = new DocBarPalette();
        }

        private void HookDocumentEvents()
        {
            try
            {
                DocumentCollection documents = AcadApp.DocumentManager;
                documents.DocumentCreated += OnDocumentCreated;
                documents.DocumentToBeDestroyed += OnDocumentToBeDestroyed;
                documents.DocumentActivated += OnDocumentActivated;
            }
            catch { }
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

            // Incremental update: add new document
            if (e.Document != null && _cachedDocuments != null && !_cachedDocuments.Contains(e.Document))
            {
                _cachedDocuments.Add(e.Document);
            }

            // Notify palette to add this document
            if (_palette != null)
            {
                _palette.AddDocument(e.Document);
            }
        }

        private void OnDocumentToBeDestroyed(object sender, DocumentDestroyedEventArgs e)
        {
            if (_isDisposed) return;

            // Incremental update: remove document
            if (e.Document != null && _cachedDocuments != null)
            {
                _cachedDocuments.Remove(e.Document);
            }

            // Notify palette to remove this document
            if (_palette != null)
            {
                _palette.RemoveDocument(e.Document);
            }
        }

        private void OnDocumentActivated(object sender, DocumentCollectionEventArgs e)
        {
            if (_isDisposed) return;

            // Only refresh UI state (active document indicator), not whole list
            if (_palette != null && e.Document != null)
            {
                _palette.SetActiveDocument(e.Document);
            }
        }

        private void RefreshDocuments()
        {
            if (_isDisposed || _palette == null) return;

            try
            {
                _palette.RefreshDocuments(_cachedDocuments);
            }
            catch { }
        }

        private static List<Document> GetOrderedDocuments(DocumentCollection documents)
        {
            List<Document> ordered = new List<Document>();
            foreach (Document doc in documents) ordered.Add(doc);
            return ordered;
        }
    }
}
