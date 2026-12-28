using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;

static class Shortcut
{
    const int flag = 0x100000;
    public static int Encode(Keys keys)
    {
        return flag | (int)keys;
    }

    public static bool Valid(int code)
    {
        int k = code & 255;
        return (code & ~0x700ff) == flag && k >= 8 && k < 255 && k != 16 && k != 17 && k != 18 && k != 91 && k != 92 && (k < 160 || k > 165) && code != Encode(Keys.Control | Keys.Alt | Keys.F8);
    }

    public static string Name(int code)
    {
        if (!Valid(code))
            return Pad.names[code];
        Keys k = (Keys)(code & 255);
        string name = k >= Keys.D0 && k <= Keys.D9 ? ((int)k - 48).ToString() : k == Keys.Return ? "Enter" : k == Keys.Escape ? "Esc" : k.ToString();
        return ((code & 0x20000) != 0 ? "Ctrl + " : "") + ((code & 0x40000) != 0 ? "Alt + " : "") + ((code & 0x10000) != 0 ? "Shift + " : "") + name;
    }

    public static Native.Input[] Sequence(int code)
    {
        var keys = new List<int>();
        if ((code & 0x20000) != 0)
            keys.Add(17);
        if ((code & 0x40000) != 0)
            keys.Add(18);
        if ((code & 0x10000) != 0)
            keys.Add(16);
        keys.Add(code & 255);
        var events = new Native.Input[keys.Count * 2];
        for (int i = 0; i < keys.Count; i++)
        {
            int key = keys[i];
            int extended = (key >= 33 && key <= 40) || key == 45 || key == 46 || key == 111 || key == 144 || (key >= 166 && key <= 183) ? 1 : 0;
            var input = new Native.Input
            {
                type = 1,
                value = new Native.Payload
                {
                    x = key,
                    y = extended
                }
            };
            events[i] = input;
            input.value.y |= 2;
            events[events.Length - i - 1] = input;
        }

        return events;
    }

    public static bool Send(int code)
    {
        if (!Valid(code))
            return false;
        if (Native.fake != null)
        {
            Native.fake(0, code);
            return true;
        }

        var seq = Sequence(code);
        return Native.SendInput((uint)seq.Length, seq, Marshal.SizeOf(typeof(Native.Input))) == seq.Length;
    }
}

class CaptureKey : Form
{
    public int result;
    Label preview;
    Button apply;
    public CaptureKey(string button, int existing)
    {
        Text = "WiiDesk   ·   " + button + I.Tr(" 키 지정");
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(428, 236);
        BackColor = Color.White;
        Font = new Font("맑은 고딕", 10);
        var title = new Label
        {
            Text = button + I.Tr(" 버튼에 지정할 키를 누르세요"),
            Font = new Font("맑은 고딕", 12, FontStyle.Bold)
        };
        title.SetBounds(20, 16, 394, 31);
        Controls.Add(title);
        var hint = new Label
        {
            Text = I.Tr("단일 키 또는 Ctrl, Alt, Shift 조합을 입력할 수 있습니다.")
        };
        hint.SetBounds(20, 50, 394, 26);
        Controls.Add(hint);
        preview = new Label
        {
            TextAlign = ContentAlignment.MiddleCenter,
            Text = I.Tr("현재   ") + Shortcut.Name(existing),
            Font = new Font("맑은 고딕", 13, FontStyle.Bold),
            BackColor = Color.FromArgb(237, 246, 249)
        };
        preview.SetBounds(20, 83, 388, 70);
        Controls.Add(preview);
        var cancel = new Button
        {
            Text = I.Tr("취소"),
            DialogResult = DialogResult.Cancel
        };
        cancel.SetBounds(180, 176, 106, 40);
        Controls.Add(cancel);
        apply = new Button
        {
            Text = I.Tr("적용"),
            Enabled = false,
            DialogResult = DialogResult.OK,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(0, 111, 105),
            ForeColor = Color.White
        };
        apply.SetBounds(298, 176, 110, 40);
        Controls.Add(apply);
    }

    public void Record(Keys k)
    {
        int code = Shortcut.Encode(k);
        if (!Shortcut.Valid(code))
            return;
        result = code;
        preview.Text = Shortcut.Name(code);
        apply.Enabled = true;
    }

    protected override bool ProcessCmdKey(ref Message m, Keys keyData)
    {
        if (m.Msg == 0x100 || m.Msg == 0x104)
        {
            Record(keyData);
            return true;
        }

        return base.ProcessCmdKey(ref m, keyData);
    }
}

partial class Desk
{
    Label[] chips = new Label[12];
    int[] undoMap;
    Button undoKeys;
    Label mapStatus;
    bool capturing;
    void MakeKeyPage()
    {
        swingConfig = B(this, "", 270, 94, 202, 40, ConfigureSwing, true);
        buttons = Put(this, new Panel { BackColor = Color.White, Visible = false }, 44, 141, 572, 340);
        for (int i = 0; i < 12; i++)
        {
            int k = i, x = 12 + i / 6 * 279, y = 11 + (i % 6) * 42;
            chips[i] = L(buttons, Pad.labels[i], x, y, 34, 32, 15, true);
            chips[i].TextAlign = ContentAlignment.MiddleCenter;
            chips[i].BackColor = i >= 10 ? Color.FromArgb(214, 245, 236) : paper;
            var c = combos[i] = Put(buttons, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Face(14), DropDownWidth = 238, MaxDropDownItems = 15, IntegralHeight = false, DropDownHeight = 330 }, x + 40, y + 3, 162, 30);
            c.AccessibleName = Pad.labels[i] + I.Tr(" 기능");
            c.Items.AddRange(Pad.names);
            c.SelectedIndexChanged += (o, e) =>
            {
                if (!ready || c.SelectedIndex < 0 || c.SelectedIndex >= Pad.names.Length)
                    return;
                Assign(k, c.SelectedIndex);
            };
            var key = B(buttons, I.Tr("키 지정"), x + 207, y, 61, 32, () => EditKey(k));
            key.Font = Face(13, true);
            key.AccessibleName = Pad.labels[i] + I.Tr(" 키보드 단축키 지정");
        }

        mapStatus = L(buttons, "", 15, 265, 325, 30, 13, true);
        L(buttons, I.Tr("Z·C는 눈차크 버튼입니다. HOME은 Windows 시작 메뉴를 엽니다."), 15, 298, 545, 30, 13);
        undoKeys = B(buttons, I.Tr("되돌리기"), 344, 264, 96, 34, () =>
        {
            if (undoMap == null)
                return;
            Pause();
            cfg.actions = undoMap;
            undoMap = null;
            Sync();
            Dirty();
        });
        B(buttons, I.Tr("기본값"), 450, 264, 106, 34, () =>
        {
            Pause();
            undoMap = (int[])cfg.actions.Clone();
            cfg.actions = new Settings().actions;
            Sync();
            Dirty();
        });
    }

    void SetChoice(int i)
    {
        var c = combos[i];
        int code = cfg.actions[i];
        if (c.Items.Count > Pad.names.Length)
            c.Items.RemoveAt(Pad.names.Length);
        if (Shortcut.Valid(code))
        {
            c.Items.Add(Shortcut.Name(code));
            c.SelectedIndex = Pad.names.Length;
        }
        else
            c.SelectedIndex = code;
    }

    void Assign(int i, int code)
    {
        if (cfg.actions[i] == code)
            return;
        Pause();
        undoMap = (int[])cfg.actions.Clone();
        ready = false;
        int oldAction = Array.IndexOf(cfg.actions, 20);
        if (code == 20 && oldAction >= 0)
        {
            cfg.actions[oldAction] = 0;
            SetChoice(oldAction);
        }

        cfg.actions[i] = code;
        SetChoice(i);
        ready = true;
        Dirty();
        PaintKeys();
    }

    void EditKey(int i)
    {
        Pause();
        capturing = true;
        try
        {
            using (var dialog = new CaptureKey(Pad.labels[i], cfg.actions[i]))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK && Shortcut.Valid(dialog.result))
                    Assign(i, dialog.result);
            }
        }
        finally
        {
            capturing = false;
            Pause();
        }
    }

    void PaintKeys()
    {
        if (!buttons.Visible)
            return;
        int b = KeysNow();
        int k = Array.IndexOf(cfg.actions, 20);
        swingConfig.Text = T("휘두르기   ·   ", "Gestures   ·   ") + (k < 0 ? T("미할당", "Off") : Pad.labels[k]);
        for (int i = 0; i < chips.Length; i++)
        {
            bool down = (b & Pad.masks[i]) != 0;
            chips[i].BackColor = down ? teal : i >= 10 ? Color.FromArgb(214, 245, 236) : paper;
            chips[i].ForeColor = down ? Color.White : ink;
        }

        undoKeys.Enabled = undoMap != null;
        mapStatus.Text = writeFailed ? I.Tr("저장 실패 · 폴더 권한 확인") : saved >= 0 ? I.Tr("저장 중…") : b != 0 ? I.Tr("입력    ") + Pad.Buttons(b) : I.Tr("목록에서 선택하거나 ‘키 지정’  ·  자동 저장");
    }
}
