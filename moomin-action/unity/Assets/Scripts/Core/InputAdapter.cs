using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MoominAction
{
    /// <summary>새 Input System / 기존 Input Manager 어느 쪽 프로젝트든 동작하는 입력 도우미. 게임 입력은 전부 여기를 거침.</summary>
    public static class InputAdapter
    {
#if ENABLE_INPUT_SYSTEM
        static bool K(Key k) => Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;
        static bool KH(Key k) => Keyboard.current != null && Keyboard.current[k].isPressed;
        static Vector2 Move_Raw()
        {
            Vector2 v = Vector2.zero;
            v.x += (KH(Key.D) || KH(Key.RightArrow) ? 1 : 0) - (KH(Key.A) || KH(Key.LeftArrow) ? 1 : 0);
            v.y += (KH(Key.W) || KH(Key.UpArrow) ? 1 : 0) - (KH(Key.S) || KH(Key.DownArrow) ? 1 : 0);
            if (Gamepad.current != null) v += Gamepad.current.leftStick.ReadValue();
            return Vector2.ClampMagnitude(v, 1f);
        }
        static Vector2 Look_Raw() { var m = Mouse.current; Vector2 d = m != null ? m.delta.ReadValue() * 0.08f : Vector2.zero; if (Gamepad.current != null) d += Gamepad.current.rightStick.ReadValue() * 3f; return d; }
        static bool AttackPressed_Raw() => (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) || K(Key.J) || (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
        static bool SprintHeld_Raw() => KH(Key.LeftShift) || (Gamepad.current != null && Gamepad.current.leftStickButton.isPressed);
        // 전투(설계서 2-1): Space 회피, 우클릭 방어, Q/E/R 스킬, Tab 타깃 고정
        static bool DodgePressed_Raw() => K(Key.Space) || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        static bool GuardHeld_Raw() => (Mouse.current != null && Mouse.current.rightButton.isPressed) || (Gamepad.current != null && Gamepad.current.leftShoulder.isPressed);
        static int SkillPressed_Raw() { if (K(Key.Q) || (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame)) return 0; if (K(Key.E) || (Gamepad.current != null && Gamepad.current.rightShoulder.wasPressedThisFrame)) return 1; if (K(Key.R) || (Gamepad.current != null && Gamepad.current.rightTrigger.wasPressedThisFrame)) return 2; return -1; }
        static bool LockOnPressed_Raw() => K(Key.Tab) || (Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame);
        public static bool RestartPressed() => K(Key.R);
        public static bool PausePressed() => K(Key.Escape) || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        public static bool InventoryPressed() => K(Key.I);
        public static bool EquipPressed() => K(Key.C);
        static bool InteractPressed_Raw() => K(Key.F) || (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);
        static bool PetCommandPressed_Raw() => K(Key.G);
        public static bool MapPressed() => K(Key.M);
        public static bool QuestDetailPressed() => K(Key.L);   // 퀘스트 판 자세히/간단히(2026-12)
        public static bool CodexPressed() => K(Key.K);
        static int QuickPressed_Raw() { Key[] ks = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 }; for (int i = 0; i < 4; i++) if (K(ks[i])) return i; return -1; }
        // ── 메뉴 조작
        public static Vector2Int NavPressed() => new Vector2Int((K(Key.D) || K(Key.RightArrow) ? 1 : 0) - (K(Key.A) || K(Key.LeftArrow) ? 1 : 0), (K(Key.W) || K(Key.UpArrow) ? 1 : 0) - (K(Key.S) || K(Key.DownArrow) ? 1 : 0));
        public static bool ConfirmPressed() => K(Key.Enter) || K(Key.E) || K(Key.Space);
        public static bool CancelPressed() => K(Key.Escape) || K(Key.Backspace);
        public static bool DropPressed() => K(Key.X);
        public static bool SortPressed() => K(Key.R);
        public static bool TabNext() => K(Key.PageDown) || K(Key.RightBracket); public static bool TabPrev() => K(Key.PageUp) || K(Key.LeftBracket);
        /// <summary>잠수 켜고 끄기(Z · 패드 A).</summary>
        static bool DiveTogglePressed_Raw() => K(Key.Z) || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
        /// <summary>물속에서 위로(Space · 패드 십자 위) / 아래로(왼쪽 Ctrl · 패드 십자 아래).</summary>
        static bool FlyTogglePressed_Raw() => K(Key.V) || (Gamepad.current != null && Gamepad.current.dpad.left.wasPressedThisFrame);
        static bool SwimUpHeld_Raw() => KH(Key.Space) || (Gamepad.current != null && Gamepad.current.dpad.up.isPressed);
        static bool SwimDownHeld_Raw() => KH(Key.LeftCtrl) || (Gamepad.current != null && Gamepad.current.dpad.down.isPressed);
        /// <summary>테스트 도구(에디터·개발 빌드에서만 UI/DebugPanel 이 읽음): F12 또는 ` = 패널 · F9 = 무적 · F10 = 한 방.</summary>
        public static bool DebugPanelPressed() => K(Key.F12) || K(Key.Backquote);
        public static bool DebugGodPressed() => K(Key.F9);
        public static bool DebugOneHitPressed() => K(Key.F10);
#else
        static bool K(KeyCode k) => Input.GetKeyDown(k);
        static Vector2 Move_Raw() => Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
        static Vector2 Look_Raw() => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 3f;
        static bool AttackPressed_Raw() => Input.GetMouseButtonDown(0) || K(KeyCode.J);
        static bool SprintHeld_Raw() => Input.GetKey(KeyCode.LeftShift);
        static bool DodgePressed_Raw() => K(KeyCode.Space);
        static bool GuardHeld_Raw() => Input.GetMouseButton(1);
        static int SkillPressed_Raw() => K(KeyCode.Q) ? 0 : K(KeyCode.E) ? 1 : K(KeyCode.R) ? 2 : -1;
        static bool LockOnPressed_Raw() => K(KeyCode.Tab);
        public static bool RestartPressed() => K(KeyCode.R);
        public static bool PausePressed() => K(KeyCode.Escape);
        public static bool InventoryPressed() => K(KeyCode.I);
        public static bool EquipPressed() => K(KeyCode.C);
        static bool InteractPressed_Raw() => K(KeyCode.F);
        static bool PetCommandPressed_Raw() => K(KeyCode.G);
        public static bool MapPressed() => K(KeyCode.M);
        public static bool QuestDetailPressed() => K(KeyCode.L);
        public static bool CodexPressed() => K(KeyCode.K);
        static int QuickPressed_Raw() { KeyCode[] ks = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4 }; for (int i = 0; i < 4; i++) if (K(ks[i])) return i; return -1; }
        public static Vector2Int NavPressed() => new Vector2Int((K(KeyCode.D) || K(KeyCode.RightArrow) ? 1 : 0) - (K(KeyCode.A) || K(KeyCode.LeftArrow) ? 1 : 0), (K(KeyCode.W) || K(KeyCode.UpArrow) ? 1 : 0) - (K(KeyCode.S) || K(KeyCode.DownArrow) ? 1 : 0));
        public static bool ConfirmPressed() => K(KeyCode.Return) || K(KeyCode.E) || K(KeyCode.Space);
        public static bool CancelPressed() => K(KeyCode.Escape) || K(KeyCode.Backspace);
        public static bool DropPressed() => K(KeyCode.X);
        public static bool SortPressed() => K(KeyCode.R);
        public static bool TabNext() => K(KeyCode.PageDown) || K(KeyCode.RightBracket); public static bool TabPrev() => K(KeyCode.PageUp) || K(KeyCode.LeftBracket);
        static bool DiveTogglePressed_Raw() => K(KeyCode.Z);
        static bool FlyTogglePressed_Raw() => K(KeyCode.V);
        static bool SwimUpHeld_Raw() => Input.GetKey(KeyCode.Space);
        static bool SwimDownHeld_Raw() => Input.GetKey(KeyCode.LeftControl);
        public static bool DebugPanelPressed() => K(KeyCode.F12) || K(KeyCode.BackQuote);
        public static bool DebugGodPressed() => K(KeyCode.F9);
        public static bool DebugOneHitPressed() => K(KeyCode.F10);
#endif
        /// <summary>연출 중(거북선 등장 등) 게임플레이 입력 잠금 — 이동·시점·공격·회피·스킬·상호작용·헤엄이 모두 멈춤(메뉴 입력은 그대로).</summary>
        public static bool Locked;
        /// <summary>자동 테스트 주입(클라우드 Unity 검증 · tools/cloud_unity): 이동은 값이 있는 동안, 누름은 한 번 쓰면 사라짐. 평소엔 비어 있어 기존 입력과 같음.</summary>
        public static Vector2? TestMove; public static bool TestAttack; public static int TestSkill = -1, TestQuick = -1;
        static bool Take(ref bool b) { bool r = b; b = false; return r; }
        static int Take(ref int v) { int r = v; v = -1; return r; }
        public static Vector2 Move() => Locked ? Vector2.zero : TestMove ?? Move_Raw();
        public static Vector2 Look() => Locked ? Vector2.zero : Look_Raw();
        public static bool AttackPressed() => Locked ? false : Take(ref TestAttack) || AttackPressed_Raw();
        public static bool SprintHeld() => Locked ? false : SprintHeld_Raw();
        public static bool DodgePressed() => Locked ? false : DodgePressed_Raw();
        public static bool GuardHeld() => Locked ? false : GuardHeld_Raw();
        public static int SkillPressed() { if (Locked) return -1; int t = Take(ref TestSkill); return t >= 0 ? t : SkillPressed_Raw(); }
        public static bool InteractPressed() => Locked ? false : InteractPressed_Raw();
        public static bool DiveTogglePressed() => Locked ? false : DiveTogglePressed_Raw();
        public static bool SwimUpHeld() => Locked ? false : SwimUpHeld_Raw();
        /// <summary>민미 날개: 날아오르기 / 내려앉기(V).</summary>
        public static bool FlyTogglePressed() => Locked ? false : FlyTogglePressed_Raw();
        public static bool SwimDownHeld() => Locked ? false : SwimDownHeld_Raw();
        public static bool LockOnPressed() => Locked ? false : LockOnPressed_Raw();
        public static int QuickPressed() { if (Locked) return -1; int t = Take(ref TestQuick); return t >= 0 ? t : QuickPressed_Raw(); }
        public static bool PetCommandPressed() => Locked ? false : PetCommandPressed_Raw();
        /// <summary>연출 넘기기(전설 두루마리 등 — 메뉴 입력이라 Locked 와 무관): 확인 키 · 좌클릭 · F.</summary>
        public static bool AdvancePressed() => ConfirmPressed() || AttackPressed_Raw() || InteractPressed_Raw();
    }
}
