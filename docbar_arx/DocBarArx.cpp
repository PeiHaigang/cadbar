#include "DocBarArx.h"
#include "acutads.h"

static const GUID kDocBarPaletteGuid =
{ 0x8e0d65a4, 0x4ac0, 0x4b22, { 0xa3, 0x6a, 0x22, 0x2c, 0x59, 0xe1, 0x3f, 0x1d } };

static DocBarPaletteSet* g_palette = NULL;
static DocBarDocReactor* g_docReactor = NULL;

BEGIN_MESSAGE_MAP(DocBarPane, CWnd)
    ON_WM_SIZE()
    ON_NOTIFY(NM_DBLCLK, 1001, OnItemActivate)
    ON_NOTIFY(LVN_ITEMACTIVATE, 1001, OnItemActivate)
END_MESSAGE_MAP()

DocBarPane::DocBarPane()
{
}

BOOL DocBarPane::CreatePane(CWnd* parent)
{
    CRect rect(0, 0, 160, 400);
    if (!Create(NULL, _T("DocBarPane"), WS_CHILD | WS_VISIBLE, rect, parent, 0))
    {
        return FALSE;
    }

    m_list.Create(WS_CHILD | WS_VISIBLE | LVS_ICON | LVS_SINGLESEL | LVS_SHOWSELALWAYS | WS_VSCROLL,
        rect, this, 1001);

    m_list.SetExtendedStyle(LVS_EX_DOUBLEBUFFER | LVS_EX_BORDERSELECT);
    m_list.SetBkColor(::GetSysColor(COLOR_WINDOW));
    m_list.SetTextBkColor(::GetSysColor(COLOR_WINDOW));
    ListView_SetIconSpacing(m_list.GetSafeHwnd(), 90, 110);

    m_images.Create(64, 64, ILC_COLOR32 | ILC_MASK, 0, 1);
    m_list.SetImageList(&m_images, LVSIL_NORMAL);

    return TRUE;
}

void DocBarPane::OnSize(UINT nType, int cx, int cy)
{
    CWnd::OnSize(nType, cx, cy);
    if (m_list.GetSafeHwnd())
    {
        m_list.MoveWindow(0, 0, cx, cy);
    }
}

void DocBarPane::OnItemActivate(NMHDR* pNMHDR, LRESULT* pResult)
{
    NMITEMACTIVATE* info = reinterpret_cast<NMITEMACTIVATE*>(pNMHDR);
    if (info == NULL)
    {
        return;
    }

    int index = info->iItem;
    if (index < 0)
    {
        return;
    }

    AcApDocument* doc = reinterpret_cast<AcApDocument*>(m_list.GetItemData(index));
    if (doc != NULL)
    {
        acDocManager->setCurDocument(doc);
    }

    if (pResult != NULL)
    {
        *pResult = 0;
    }
}

void DocBarPane::UpdateDocuments()
{
    m_list.DeleteAllItems();
    ClearImages();

    AcApDocumentIterator* iter = acDocManager->newAcApDocumentIterator();
    if (iter == NULL)
    {
        return;
    }

    int index = 0;
    for (; !iter->done(); iter->step())
    {
        AcApDocument* doc = iter->document();
        if (doc == NULL)
        {
            continue;
        }

        HBITMAP thumbnail = CreateThumbnailBitmap(doc->database());
        CBitmap bmp;
        bmp.Attach(thumbnail);
        m_images.Add(&bmp, RGB(0, 0, 0));
        bmp.Detach();
        ::DeleteObject(thumbnail);

        CString text = BuildDisplayText(doc);
        int itemIndex = m_list.InsertItem(index, text, index);
        m_list.SetItemData(itemIndex, reinterpret_cast<DWORD_PTR>(doc));
        index++;
    }

    delete iter;
    RefreshActiveDocument();
}

void DocBarPane::RefreshActiveDocument()
{
    AcApDocument* active = acDocManager->curDocument();
    int count = m_list.GetItemCount();

    for (int i = 0; i < count; ++i)
    {
        AcApDocument* doc = reinterpret_cast<AcApDocument*>(m_list.GetItemData(i));
        if (doc == active)
        {
            m_list.SetItemState(i, LVIS_SELECTED | LVIS_FOCUSED, LVIS_SELECTED | LVIS_FOCUSED);
            m_list.EnsureVisible(i, FALSE);
        }
        else
        {
            m_list.SetItemState(i, 0, LVIS_SELECTED);
        }
    }
}

void DocBarPane::ClearImages()
{
    m_images.DeleteImageList();
    m_images.Create(64, 64, ILC_COLOR32 | ILC_MASK, 0, 1);
    m_list.SetImageList(&m_images, LVSIL_NORMAL);
}

HBITMAP DocBarPane::CreatePlaceholderBitmap()
{
    const int size = 64;
    HDC hdc = ::GetDC(NULL);
    HBITMAP bitmap = ::CreateCompatibleBitmap(hdc, size, size);
    HDC mem = ::CreateCompatibleDC(hdc);
    HGDIOBJ old = ::SelectObject(mem, bitmap);
    HBRUSH brush = ::CreateSolidBrush(RGB(40, 40, 40));
    RECT rect = { 0, 0, size, size };
    ::FillRect(mem, &rect, brush);
    ::DeleteObject(brush);
    HPEN pen = ::CreatePen(PS_SOLID, 1, RGB(120, 120, 120));
    HGDIOBJ oldPen = ::SelectObject(mem, pen);
    ::Rectangle(mem, 2, 2, size - 2, size - 2);
    ::SelectObject(mem, oldPen);
    ::DeleteObject(pen);
    ::SelectObject(mem, old);
    ::DeleteDC(mem);
    ::ReleaseDC(NULL, hdc);
    return bitmap;
}

HBITMAP DocBarPane::CreateThumbnailBitmap(AcDbDatabase* db)
{
    if (db == NULL)
    {
        return CreatePlaceholderBitmap();
    }

    BITMAPINFO* bmi = db->thumbnailBitmap();
    if (bmi == NULL)
    {
        return CreatePlaceholderBitmap();
    }

    int colorCount = bmi->bmiHeader.biClrUsed;
    if (colorCount == 0 && bmi->bmiHeader.biBitCount <= 8)
    {
        colorCount = 1 << bmi->bmiHeader.biBitCount;
    }

    BYTE* bits = reinterpret_cast<BYTE*>(bmi);
    bits += sizeof(BITMAPINFOHEADER) + sizeof(RGBQUAD) * colorCount;

    HDC hdc = ::GetDC(NULL);
    HBITMAP bitmap = ::CreateDIBitmap(hdc, &bmi->bmiHeader, CBM_INIT, bits, bmi, DIB_RGB_COLORS);
    ::ReleaseDC(NULL, hdc);

    acdbFree(bmi);

    if (bitmap == NULL)
    {
        return CreatePlaceholderBitmap();
    }

    return bitmap;
}

CString DocBarPane::BuildDisplayText(AcApDocument* doc) const
{
    CString title = doc->docTitle();
    if (title.IsEmpty())
    {
        title = _T("<未命名>");
    }

    CString layout = _T("Layout");
    if (doc->database() && doc->database()->tilemode())
    {
        layout = _T("Model");
    }

    CString result;
    result.Format(_T("%s [%s]"), title, layout);
    return result;
}

DocBarPaletteSet::DocBarPaletteSet()
    : CAdUiPaletteSet(_T("DocBar"), kDocBarPaletteGuid)
{
    SetStyle(PSS_AUTOHIDE | PSS_CLOSE_BUTTON | PSS_PROPERTIES_MENU);
    EnableDocking(CBRS_ALIGN_LEFT | CBRS_ALIGN_RIGHT);
    SetMinimumSize(CSize(140, 200));
    SetSize(CSize(160, 450));

    m_pane.CreatePane(this);
    AddPalette(_T("Documents"), &m_pane);
}

DocBarPaletteSet::~DocBarPaletteSet()
{
}

void DocBarPaletteSet::ShowPalette()
{
    SetVisible(TRUE);
    UpdateDocuments();
}

void DocBarPaletteSet::UpdateDocuments()
{
    m_pane.UpdateDocuments();
}

void DocBarPaletteSet::RefreshActiveDocument()
{
    m_pane.RefreshActiveDocument();
}

DocBarDocReactor::DocBarDocReactor(DocBarPaletteSet* palette)
    : m_palette(palette)
{
}

void DocBarDocReactor::documentCreated(AcApDocument* pDoc)
{
    if (m_palette)
    {
        m_palette->UpdateDocuments();
    }
}

void DocBarDocReactor::documentToBeDestroyed(AcApDocument* pDoc)
{
    if (m_palette)
    {
        m_palette->UpdateDocuments();
    }
}

void DocBarDocReactor::documentActivated(AcApDocument* pDoc)
{
    if (m_palette)
    {
        m_palette->RefreshActiveDocument();
    }
}

class DocBarApp : public AcRxArxApp
{
public:
    DocBarApp() : AcRxArxApp() {}

    virtual AcRx::AppRetCode On_kInitAppMsg(void* pkt)
    {
        AcRx::AppRetCode ret = AcRxArxApp::On_kInitAppMsg(pkt);

        acrxUnlockApplication(pkt);
        acrxRegisterAppMDIAware(pkt);

        if (g_palette == NULL)
        {
            g_palette = new DocBarPaletteSet();
        }

        if (g_docReactor == NULL)
        {
            g_docReactor = new DocBarDocReactor(g_palette);
            acDocManager->addReactor(g_docReactor);
        }

        acedRegCmds->addCommand(_T("DOCBAR_CMDS"), _T("DOCBAR"), _T("DOCBAR"), ACRX_CMD_MODAL, &DocBarApp::ShowDocBar);
        acedRegCmds->addCommand(_T("DOCBAR_CMDS"), _T("DOCBARNEXT"), _T("DOCBARNEXT"), ACRX_CMD_MODAL, &DocBarApp::ActivateNext);
        acedRegCmds->addCommand(_T("DOCBAR_CMDS"), _T("DOCBARPREV"), _T("DOCBARPREV"), ACRX_CMD_MODAL, &DocBarApp::ActivatePrev);

        return ret;
    }

    virtual AcRx::AppRetCode On_kUnloadAppMsg(void* pkt)
    {
        if (g_docReactor)
        {
            acDocManager->removeReactor(g_docReactor);
            delete g_docReactor;
            g_docReactor = NULL;
        }

        if (g_palette)
        {
            delete g_palette;
            g_palette = NULL;
        }

        return AcRxArxApp::On_kUnloadAppMsg(pkt);
    }

    static void ShowDocBar()
    {
        if (g_palette)
        {
            g_palette->ShowPalette();
        }
    }

    static void ActivateNext()
    {
        AcApDocumentIterator* iter = acDocManager->newAcApDocumentIterator();
        if (iter == NULL)
        {
            return;
        }

        AcApDocument* active = acDocManager->curDocument();
        AcApDocument* first = NULL;
        AcApDocument* next = NULL;

        for (; !iter->done(); iter->step())
        {
            AcApDocument* doc = iter->document();
            if (first == NULL)
            {
                first = doc;
            }

            if (active == doc)
            {
                iter->step();
                if (!iter->done())
                {
                    next = iter->document();
                }
                break;
            }
        }

        delete iter;

        if (next == NULL)
        {
            next = first;
        }

        if (next != NULL)
        {
            acDocManager->setCurDocument(next);
        }
    }

    static void ActivatePrev()
    {
        AcApDocumentIterator* iter = acDocManager->newAcApDocumentIterator();
        if (iter == NULL)
        {
            return;
        }

        AcApDocument* active = acDocManager->curDocument();
        AcApDocument* prev = NULL;
        AcApDocument* last = NULL;

        for (; !iter->done(); iter->step())
        {
            AcApDocument* doc = iter->document();
            if (doc == active)
            {
                break;
            }
            last = doc;
        }

        if (!iter->done())
        {
            while (!iter->done())
            {
                last = iter->document();
                iter->step();
            }
        }

        delete iter;

        if (last == active)
        {
            prev = NULL;
        }
        else
        {
            prev = last;
        }

        if (prev == NULL)
        {
            iter = acDocManager->newAcApDocumentIterator();
            if (iter != NULL)
            {
                while (!iter->done())
                {
                    prev = iter->document();
                    iter->step();
                }
                delete iter;
            }
        }

        if (prev != NULL)
        {
            acDocManager->setCurDocument(prev);
        }
    }
};

ACRX_DEFINE_MEMBERS(DocBarApp)

extern "C" AcRx::AppRetCode acrxEntryPoint(AcRx::AppMsgCode msg, void* pkt)
{
    static DocBarApp app;
    switch (msg)
    {
    case AcRx::kInitAppMsg:
        return app.On_kInitAppMsg(pkt);
    case AcRx::kUnloadAppMsg:
        return app.On_kUnloadAppMsg(pkt);
    default:
        return AcRx::kRetOK;
    }
}
