Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

''' <summary>
''' Popup dei promemoria in basso a destra: campanella che squilla in alto a sinistra, X in alto a destra, una riga per attività
''' con il colore dell'attività (come nel calendario) e bordo che lampeggia nel colore della prima. Clic: apre l'app; Esc o X: chiude.
''' Il pulsante ✓▾ di ogni riga apre un menu: Completata o Posticipa; la riga sparisce, l'ultima chiude il popup.
''' </summary>
Public Class ReminderPopup
    Inherits Form

    Public Event Opened()
    Public Event Completed(id As String)
    Public Event Snoozed(id As String, minutes As Integer)

    Private Const W As Integer = 400, HeadH As Integer = 34, Pad As Integer = 10, Gap As Integer = 6, Border As Integer = 3
    Private ReadOnly _items As New List(Of (Id As String, Text As String, Color As Color, Rect As Rectangle))
    Private ReadOnly _more As String
    Private _moreRect As Rectangle
    Private ReadOnly _menu As New ContextMenuStrip()
    Private _menuId As String
    Private ReadOnly _accent As Color
    Private ReadOnly _timer As New Timer() With {.Interval = 40}
    Private ReadOnly _textFont As New Font("Segoe UI", 10)
    Private ReadOnly _headFont As New Font("Segoe UI", 9.5F, FontStyle.Bold)
    Private ReadOnly _bellFont As New Font("Segoe UI Emoji", 12)
    Private _tick As Integer
    Private _k As Single = 1

    Public Sub New(items As IEnumerable(Of (Id As String, Text As String, Color As String)), more As Integer)
        FormBorderStyle = FormBorderStyle.None
        ShowInTaskbar = False
        TopMost = True
        StartPosition = FormStartPosition.Manual
        BackColor = Color.White
        Text = "Calendizer – promemoria"
        SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.UserPaint, True)
        _k = DeviceDpi / 96.0F
        For Each it In items
            _items.Add((it.Id, it.Text, ParseColor(it.Color), Rectangle.Empty))
        Next
        If more > 0 Then _more = $"…e altre {more}"
        _accent = If(_items.Count > 0, _items(0).Color, Color.SteelBlue)
        LayoutItems()
        _menu.Items.Add("Completata", Nothing, Sub(s, e) Act(Sub(id) RaiseEvent Completed(id)))
        _menu.Items.Add(New ToolStripSeparator())
        For Each m In {30, 60, 120}
            Dim mm = m
            _menu.Items.Add(If(m = 30, "Posticipa di 30 minuti", $"Posticipa di {m \ 60} or{If(m = 60, "a", "e")}"), Nothing,
                            Sub(s, e) Act(Sub(id) RaiseEvent Snoozed(id, mm)))
        Next
        AddHandler _timer.Tick, Sub(s, e)
                                    _tick += 1
                                    Invalidate()
                                End Sub
        _timer.Start()
    End Sub

    ''' <summary>Calcola le righe e l'altezza; il popup resta ancorato in basso.</summary>
    Private Sub LayoutItems()
        Dim y = S(HeadH)
        For i = 0 To _items.Count - 1
            Dim it = _items(i)
            Dim h = Math.Max(TextRenderer.MeasureText(it.Text, _textFont, New Size(S(W - 2 * Pad - 18 - CheckW), 0), TextFormatFlags.WordBreak).Height + S(12), S(32))
            _items(i) = (it.Id, it.Text, it.Color, New Rectangle(S(Pad), y, S(W - 2 * Pad), h))
            y += h + S(Gap)
        Next
        If _more IsNot Nothing Then
            _moreRect = New Rectangle(S(Pad), y, S(W - 2 * Pad), S(20))
            y += S(20) + S(Gap)
        End If
        Dim oldBottom = Bottom
        ClientSize = New Size(S(W), y + S(Pad - Gap))
        If Visible Then Top = oldBottom - Height
        Invalidate()
    End Sub

    Private Const CheckW As Integer = 40
    Private Function CheckRect(r As Rectangle) As Rectangle
        Return New Rectangle(r.Right - S(CheckW) - S(4), r.Y + (r.Height - S(26)) \ 2, S(CheckW), S(26))
    End Function

    Private Sub Act(raise As Action(Of String))
        Dim id = _menuId
        Dim i = _items.FindIndex(Function(x) x.Id = id)
        If i < 0 Then Return ' doppio clic sul menu: riga già tolta
        _items.RemoveAt(i)
        raise(id)
        If _items.Count = 0 AndAlso _more Is Nothing Then Close() Else LayoutItems()
    End Sub

    Private Function S(v As Integer) As Integer
        Return CInt(v * _k)
    End Function

    Private Shared Function ParseColor(html As String) As Color
        Try
            Return ColorTranslator.FromHtml(html)
        Catch
            Return Color.Gray ' colore non valido nei dati: il popup deve comparire comunque
        End Try
    End Function

    Private ReadOnly Property CloseRect As Rectangle
        Get
            Return New Rectangle(ClientSize.Width - S(32), S(5), S(24), S(24))
        End Get
    End Property

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim g = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit

        ' Campanella: per ~1 s ogni 3 s oscilla attorno al gancio, poi sta ferma
        Dim phase = _tick Mod 75
        Dim angle = If(phase < 25, CSng(22 * Math.Sin(phase * 0.9) * (1 - phase / 25.0)), 0F)
        Dim pivot As New PointF(S(20), S(8))
        Dim st = g.Save()
        g.TranslateTransform(pivot.X, pivot.Y)
        g.RotateTransform(angle)
        Using b As New SolidBrush(_accent)
            g.DrawString(ChrW(&HD83D) & ChrW(&HDD14), _bellFont, b, -S(11), -S(3))
        End Using
        g.Restore(st)
        TextRenderer.DrawText(g, "Promemoria", _headFont, New Point(S(36), S(9)), Color.FromArgb(34, 34, 34))
        TextRenderer.DrawText(g, "✕", _headFont, CloseRect, Color.FromArgb(102, 102, 102), TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)

        ' Righe: sfondo tenue + barra a sinistra nel colore dell'attività, come nel calendario
        For Each it In _items
            Using bg As New SolidBrush(Color.FromArgb(64, it.Color)), bar As New SolidBrush(it.Color)
                g.FillRectangle(bg, it.Rect)
                g.FillRectangle(bar, it.Rect.X, it.Rect.Y, S(4), it.Rect.Height)
            End Using
            Dim tr = New Rectangle(it.Rect.X + S(12), it.Rect.Y + S(6), it.Rect.Width - S(18 + CheckW), it.Rect.Height - S(6))
            TextRenderer.DrawText(g, it.Text, _textFont, tr, Color.FromArgb(34, 34, 34), TextFormatFlags.WordBreak)
            Dim cr = CheckRect(it.Rect)
            g.FillRectangle(Brushes.White, cr)
            Using p As New Pen(it.Color)
                g.DrawRectangle(p, cr.X, cr.Y, cr.Width - 1, cr.Height - 1)
            End Using
            TextRenderer.DrawText(g, "✓▾", _headFont, cr, Color.FromArgb(34, 34, 34), TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
        Next
        If _more IsNot Nothing Then TextRenderer.DrawText(g, _more, _textFont, _moreRect, Color.FromArgb(102, 102, 102), TextFormatFlags.Left)

        ' Bordo lampeggiante (~2 volte al secondo) nel colore della prima attività
        Dim blink = (_tick \ 12) Mod 2 = 0
        Using p As New Pen(If(blink, _accent, Color.FromArgb(221, 221, 221)), S(Border)) With {.Alignment = PenAlignment.Inset}
            g.SmoothingMode = SmoothingMode.None
            g.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1)
        End Using
    End Sub

    Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
        MyBase.OnMouseMove(e)
        Cursor = Cursors.Hand
    End Sub

    Protected Overrides Sub OnMouseClick(e As MouseEventArgs)
        MyBase.OnMouseClick(e)
        For Each it In _items
            Dim cr = CheckRect(it.Rect)
            If cr.Contains(e.Location) Then
                _menuId = it.Id
                _menu.Show(Me, New Point(cr.Left, cr.Bottom))
                Return
            End If
        Next
        If Not CloseRect.Contains(e.Location) Then RaiseEvent Opened()
        Close()
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = Keys.Escape Then
            Close()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _timer.Dispose()
            _menu.Dispose()
            _textFont.Dispose()
            _headFont.Dispose()
            _bellFont.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class
