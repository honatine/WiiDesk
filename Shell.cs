using System;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Shell;
using System.Runtime.InteropServices;

partial class Desk
{
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int SetCurrentProcessExplicitAppUserModelID(string id);
    static EventWaitHandle quitSignal, toggleSignal;
    static int taskCount = -1;
    bool exiting;
    void ExitDesk()
    {
        exiting = true;
        if (aim != null)
            aim.Close();
        foreach (Form form in OwnedForms)
            if (form is CaptureKey)
                form.Close();
        Close();
    }

    void MinimizeDesk()
    {
        WindowState = FormWindowState.Minimized;
    }

    static void PublishTasks()
    {
        try
        {
            var list = new JumpList
            {
                ShowRecentCategory = false,
                ShowFrequentCategory = false
            };
            string[] names =
            {
                I.Tr("WiiDesk 열기"),
                I.Tr("마우스 시작 / 정지"),
                I.Tr("완전 종료")
            };
            string[] args =
            {
                "--show",
                "--toggle",
                "--exit"
            };
            for (int i = 0; i < 3; i++)
            {
                list.JumpItems.Add(new JumpTask { Title = names[i], ApplicationPath = Application.ExecutablePath, Arguments = args[i], IconResourcePath = Application.ExecutablePath, IconResourceIndex = 0, WorkingDirectory = Application.StartupPath });
            }

            list.Apply();
            taskCount = list.JumpItems.Count;
        }
        catch (Exception)
        {
            taskCount = -2;
        }
    }

    readonly object inputGate = new object ();
    System.Threading.Timer watchdog;
    volatile int latestKeys;
    int pinRequest, centerChanged;
    volatile bool stopInput;
    void SetLive(bool enable, int keys)
    {
        lock (inputGate)
        {
            pad.Enable(enable, keys);
            if (!enable)
                bridge.Finish(false, true);
        }
    }

    void CheckInput(object state)
    {
        lock (inputGate)
        {
            if (stopInput)
                return;
            long now = sw.ElapsedMilliseconds;
            bridge.now = now;
            pad.Watch(now);
            bridge.Finish(pad.dragging, !pad.live);
        }
    }

    void Receive(Frame f)
    {
        // The HID thread owns motion and button transitions. The UI queue is only a preview.
        lock (inputGate)
        {
            if (stopInput)
                return;
            f.stamp = sw.ElapsedMilliseconds;
            latestKeys = f.buttons;
            bridge.now = f.stamp;
            bridge.bounds = pad.screen;
            if (startOnConnect && !guiding && !editingRange)
            {
                startOnConnect = false;
                pad.Enable(true, f.buttons);
            }

            if (aim == null && !capturing && !guiding && !editingRange)
            {
                double oldX = cfg.cx, oldY = cfg.cy;
                pad.Feed(f, f.stamp);
                if (oldX != cfg.cx || oldY != cfg.cy)
                    Interlocked.Exchange(ref centerChanged, 1);
            }

            bridge.Finish(pad.dragging, !pad.live);
        }

        frames.Enqueue(f);
        while (frames.Count > 60)
        {
            Frame old;
            frames.TryDequeue(out old);
        }
    }
}
