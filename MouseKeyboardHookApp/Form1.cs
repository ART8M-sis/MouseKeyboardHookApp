using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MouseKeyboardHookApp
{
    public partial class Form1 : Form
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WH_MOUSE_LL = 14;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const int WM_MOUSEMOVE = 0x0200;

        // Виртуальные коды клавиш
        private const int VK_LCONTROL = 0xA2;
        private const int VK_RCONTROL = 0xA3;
        private const int VK_LSHIFT = 0xA0;
        private const int VK_RSHIFT = 0xA1;
        private const int VK_LMENU = 0xA4;
        private const int VK_RMENU = 0xA5;
        private const int VK_CONTROL = 0x11;
        private const int VK_SHIFT = 0x10;
        private const int VK_MENU = 0x12;
        private const int VK_Q = 0x51;

        private IntPtr _keyboardHookId = IntPtr.Zero;
        private IntPtr _mouseHookId = IntPtr.Zero;

        private LowLevelKeyboardProc _keyboardProc;
        private LowLevelMouseProc _mouseProc;

        private bool _ctrlPressed;
        private bool _shiftPressed;
        private bool _isMouseConstrained;
        private Rectangle _mouseConstraintArea;
        private bool _isFormVisible = true;

        public Form1()
        {
            InitializeComponent();
            this.Text = "Hook Demo - Ctrl+Shift+Q показать/скрыть, Alt ограничить мышь";
            this.Size = new Size(500, 200);
            this.StartPosition = FormStartPosition.CenterScreen;

            Label label = new Label
            {
                Text = "Ctrl+Shift+Q : показать / скрыть окно\n" +
                       "Удерживайте Alt : ограничить курсор областью 500×500 в центре экрана",
                Location = new Point(20, 20),
                AutoSize = true,
                Font = new Font("Arial", 10)
            };
            this.Controls.Add(label);

            CalculateConstraintArea();
            SetupHooks();
        }

        private void CalculateConstraintArea()
        {
            Screen screen = Screen.PrimaryScreen;
            int halfSize = 250;
            _mouseConstraintArea = new Rectangle(
                screen.Bounds.Width / 2 - halfSize,
                screen.Bounds.Height / 2 - halfSize,
                halfSize * 2,
                halfSize * 2
            );
        }

        private void SetupHooks()
        {
            _keyboardProc = KeyboardHookCallback;
            _mouseProc = MouseHookCallback;

            _keyboardHookId = SetWindowsHookEx(WH_KEYBOARD_LL, _keyboardProc, IntPtr.Zero, 0);
            _mouseHookId = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, IntPtr.Zero, 0);

            if (_keyboardHookId == IntPtr.Zero || _mouseHookId == IntPtr.Zero)
            {
                MessageBox.Show(
                    "Не удалось установить хуки.\nКод ошибки: " + Marshal.GetLastWin32Error() +
                    "\n\nЗапустите программу от имени администратора.",
                    "Требуются права администратора",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
        }

        private bool IsModifier(int vkCode)
        {
            return vkCode == VK_LCONTROL || vkCode == VK_RCONTROL || vkCode == VK_CONTROL ||
                   vkCode == VK_LSHIFT || vkCode == VK_RSHIFT || vkCode == VK_SHIFT ||
                   vkCode == VK_LMENU || vkCode == VK_RMENU || vkCode == VK_MENU;
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && lParam != IntPtr.Zero)
            {
                int vkCode = Marshal.ReadInt32(lParam);
                bool isKeyDown = wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN;
                bool isKeyUp = wParam == (IntPtr)WM_KEYUP || wParam == (IntPtr)WM_SYSKEYUP;

                // Отслеживание модификаторов
                if (vkCode == VK_LCONTROL || vkCode == VK_RCONTROL || vkCode == VK_CONTROL)
                    _ctrlPressed = isKeyDown;
                else if (vkCode == VK_LSHIFT || vkCode == VK_RSHIFT || vkCode == VK_SHIFT)
                    _shiftPressed = isKeyDown;
                else if (vkCode == VK_LMENU || vkCode == VK_RMENU || vkCode == VK_MENU)
                    _isMouseConstrained = isKeyDown;
                // Комбинация Ctrl+Shift+Q
                else if (isKeyDown && vkCode == VK_Q && _ctrlPressed && _shiftPressed)
                    ToggleFormVisibility();
            }

            return CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)WM_MOUSEMOVE && _isMouseConstrained)
            {
                MSLLHOOKSTRUCT mouseInfo = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                int x = mouseInfo.pt.x;
                int y = mouseInfo.pt.y;

                if (x < _mouseConstraintArea.Left || x > _mouseConstraintArea.Right ||
                    y < _mouseConstraintArea.Top || y > _mouseConstraintArea.Bottom)
                {
                    SetCursorPos(
                        Math.Clamp(x, _mouseConstraintArea.Left, _mouseConstraintArea.Right),
                        Math.Clamp(y, _mouseConstraintArea.Top, _mouseConstraintArea.Bottom)
                    );
                    return (IntPtr)1;
                }
            }

            return CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
        }

        private void ToggleFormVisibility()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(ToggleFormVisibility));
                return;
            }

            _isFormVisible = !_isFormVisible;
            this.Visible = _isFormVisible;
            this.ShowInTaskbar = _isFormVisible;

            if (_isFormVisible)
            {
                this.WindowState = FormWindowState.Normal;
                this.BringToFront();
                this.Activate();
            }
            else
            {
                this.WindowState = FormWindowState.Minimized;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            UnhookWindowsHookEx(_keyboardHookId);
            UnhookWindowsHookEx(_mouseHookId);
            base.OnFormClosing(e);
        }

        // P/Invoke
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int X, int Y);

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int x; public int y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }
    }
}