#define UNICODE
#define _UNICODE
#include <windows.h>
#include <commctrl.h>

enum ButtonRole { SecondaryButton, PrimaryButton, CheckBox };

static COLORREF ButtonFill(UINT_PTR role, BOOL enabled, BOOL down, BOOL hot)
{
    if (!enabled) return RGB(53, 42, 53);
    if (role == PrimaryButton) {
        if (down) return RGB(117, 50, 39);
        return hot ? RGB(157, 73, 49) : RGB(135, 58, 42);
    }
    if (down) return RGB(63, 44, 62);
    return hot ? RGB(83, 57, 78) : RGB(65, 45, 64);
}

static void PaintButton(HWND hwnd, HDC dc, const RECT *bounds, UINT_PTR role)
{
    LRESULT state = SendMessageW(hwnd, BM_GETSTATE, 0, 0);
    UINT uiState = (UINT)SendMessageW(hwnd, WM_QUERYUISTATE, 0, 0);
    BOOL enabled = IsWindowEnabled(hwnd);
    BOOL focused = enabled && GetFocus() == hwnd && !(uiState & UISF_HIDEFOCUS);
    BOOL down = (state & BST_PUSHED) != 0;
    POINT pointer;
    BOOL hot = GetCursorPos(&pointer) && WindowFromPoint(pointer) == hwnd;
    int dpi = GetDeviceCaps(dc, LOGPIXELSY);
    RECT textBounds = *bounds;
    RECT shape = *bounds;

    HBRUSH background = CreateSolidBrush(RGB(24, 17, 27));
    FillRect(dc, bounds, background);
    DeleteObject(background);

    if (role == CheckBox) {
        int box = MulDiv(14, dpi, 96);
        shape.top = (bounds->bottom - box) / 2;
        shape.bottom = shape.top + box;
        shape.right = box;
        textBounds.left = box + MulDiv(7, dpi, 96);
    }

    HBRUSH fill = CreateSolidBrush(ButtonFill(role, enabled, down, hot));
    COLORREF borderColor = focused ? RGB(255, 210, 158) :
        role == PrimaryButton ? RGB(221, 137, 111) : RGB(174, 123, 155);
    HPEN border = CreatePen(PS_SOLID, focused ? MulDiv(2, dpi, 96) : 1, borderColor);
    HGDIOBJ oldBrush = SelectObject(dc, fill);
    HGDIOBJ oldPen = SelectObject(dc, border);
    int radius = MulDiv(role == CheckBox ? 5 : 13, dpi, 96);
    RoundRect(dc, shape.left, shape.top, shape.right, shape.bottom, radius, radius);
    SelectObject(dc, oldPen);
    SelectObject(dc, oldBrush);
    DeleteObject(border);
    DeleteObject(fill);

    if (role == CheckBox && SendMessageW(hwnd, BM_GETCHECK, 0, 0) == BST_CHECKED) {
        HPEN tick = CreatePen(PS_SOLID, MulDiv(2, dpi, 96), RGB(255, 218, 174));
        oldPen = SelectObject(dc, tick);
        int size = shape.right - shape.left;
        MoveToEx(dc, shape.left + size / 4, shape.top + size / 2, NULL);
        LineTo(dc, shape.left + size * 5 / 12, shape.top + size * 2 / 3);
        LineTo(dc, shape.left + size * 3 / 4, shape.top + size / 3);
        SelectObject(dc, oldPen);
        DeleteObject(tick);
    }

    WCHAR text[256];
    GetWindowTextW(hwnd, text, ARRAYSIZE(text));
    HFONT font = (HFONT)SendMessageW(hwnd, WM_GETFONT, 0, 0);
    HGDIOBJ oldFont = SelectObject(dc, font ? font : GetStockObject(DEFAULT_GUI_FONT));
    SetBkMode(dc, TRANSPARENT);
    SetTextColor(dc, enabled ? RGB(255, 245, 237) : RGB(203, 185, 199));
    UINT align = role == CheckBox ? DT_LEFT : DT_CENTER;
    UINT hidePrefix = uiState & UISF_HIDEACCEL ? DT_HIDEPREFIX : 0;
    DrawTextW(dc, text, -1, &textBounds, align | hidePrefix | DT_SINGLELINE | DT_VCENTER | DT_END_ELLIPSIS);
    SelectObject(dc, oldFont);
}

static LRESULT CALLBACK InstallerButton(HWND hwnd, UINT message, WPARAM wParam, LPARAM lParam,
                                        UINT_PTR subclassId, DWORD_PTR role)
{
    switch (message) {
        case WM_ERASEBKGND:
            return 1;
        case WM_PAINT: {
            PAINTSTRUCT paint;
            RECT bounds;
            HDC dc = BeginPaint(hwnd, &paint);
            GetClientRect(hwnd, &bounds);
            HDC buffer = CreateCompatibleDC(dc);
            HBITMAP image = buffer ? CreateCompatibleBitmap(dc, bounds.right, bounds.bottom) : NULL;
            if (image) {
                HGDIOBJ previous = SelectObject(buffer, image);
                PaintButton(hwnd, buffer, &bounds, role);
                BitBlt(dc, 0, 0, bounds.right, bounds.bottom, buffer, 0, 0, SRCCOPY);
                SelectObject(buffer, previous);
                DeleteObject(image);
            } else {
                PaintButton(hwnd, dc, &bounds, role);
            }
            if (buffer) DeleteDC(buffer);
            EndPaint(hwnd, &paint);
            return 0;
        }
        case WM_PRINTCLIENT: {
            RECT bounds;
            GetClientRect(hwnd, &bounds);
            PaintButton(hwnd, (HDC)wParam, &bounds, role);
            return 0;
        }
        case WM_MOUSEMOVE: {
            TRACKMOUSEEVENT track = { sizeof(track), TME_LEAVE, hwnd, 0 };
            TrackMouseEvent(&track);
            break;
        }
        case WM_NCDESTROY:
            RemoveWindowSubclass(hwnd, InstallerButton, subclassId);
            return DefSubclassProc(hwnd, message, wParam, lParam);
    }

    LRESULT result = DefSubclassProc(hwnd, message, wParam, lParam);
    switch (message) {
        case WM_MOUSEMOVE: case WM_MOUSELEAVE: case WM_ENABLE:
        case WM_LBUTTONDOWN: case WM_LBUTTONUP: case WM_CAPTURECHANGED:
        case WM_SETFOCUS: case WM_KILLFOCUS: case WM_UPDATEUISTATE:
        case WM_SETTEXT: case WM_SETFONT: case BM_SETCHECK: case BM_SETSTATE:
            InvalidateRect(hwnd, NULL, FALSE);
            break;
    }
    return result;
}

__declspec(dllexport) BOOL StyleInstallerButton(HWND hwnd, UINT role)
{
    if (!IsWindow(hwnd) || role > CheckBox) return FALSE;
    BOOL styled = SetWindowSubclass(hwnd, InstallerButton, 1, role);
    if (styled) InvalidateRect(hwnd, NULL, FALSE);
    return styled;
}

static BOOL CALLBACK DetachInstallerButton(HWND hwnd, LPARAM unused)
{
    (void)unused;
    RemoveWindowSubclass(hwnd, InstallerButton, 1);
    return TRUE;
}

__declspec(dllexport) void RemoveInstallerTheme(HWND hwnd)
{
    if (IsWindow(hwnd)) EnumChildWindows(hwnd, DetachInstallerButton, 0);
}
