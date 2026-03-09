#pragma once

#include "rxregsvc.h"
#include "aced.h"
#include "adslib.h"
#include "acdocman.h"
#include "dbapserv.h"
#include "aduiPalette.h"
#include <afxwin.h>
#include <afxcmn.h>

class DocBarPane : public CWnd
{
public:
    DocBarPane();
    BOOL CreatePane(CWnd* parent);
    void UpdateDocuments();
    void RefreshActiveDocument();

protected:
    afx_msg void OnSize(UINT nType, int cx, int cy);
    afx_msg void OnItemActivate(NMHDR* pNMHDR, LRESULT* pResult);
    DECLARE_MESSAGE_MAP()

private:
    void ClearImages();
    HBITMAP CreatePlaceholderBitmap();
    HBITMAP CreateThumbnailBitmap(AcDbDatabase* db);
    CString BuildDisplayText(AcApDocument* doc) const;

    CListCtrl m_list;
    CImageList m_images;
};

class DocBarPaletteSet : public CAdUiPaletteSet
{
public:
    DocBarPaletteSet();
    ~DocBarPaletteSet();

    void ShowPalette();
    void UpdateDocuments();
    void RefreshActiveDocument();

private:
    DocBarPane m_pane;
};

class DocBarDocReactor : public AcApDocManagerReactor
{
public:
    DocBarDocReactor(DocBarPaletteSet* palette);

    virtual void documentCreated(AcApDocument* pDoc);
    virtual void documentToBeDestroyed(AcApDocument* pDoc);
    virtual void documentActivated(AcApDocument* pDoc);

private:
    DocBarPaletteSet* m_palette;
};
