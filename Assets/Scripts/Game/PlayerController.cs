using UnityEngine;

namespace BalconyDefense
{
    /// <summary>站在二楼阳台上的玩家：鼠标视角（上下自由俯视/仰视，水平 360°）、暂停、切换武器。</summary>
    public class PlayerController : MonoBehaviour
    {
        public float sensX = 2.4f, sensY = 2.0f;

        float yaw, pitch;
        public float KickPitch;      // 武器后坐叠加（由 WeaponSystem 写入并衰减）
        public Camera Cam { get; private set; }

        void Awake() { Cam = GetComponentInChildren<Camera>(); }

        void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (Input.GetKeyDown(KeyCode.Escape) && gm != null &&
                (gm.State == GameState.Playing || gm.State == GameState.Paused))
                gm.Pause(gm.State == GameState.Playing);

            bool uiOpen = gm == null || gm.State != GameState.Playing;
            Cursor.lockState = uiOpen ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = uiOpen;
            if (uiOpen) return;

            yaw += Input.GetAxis("Mouse X") * sensX;                       // 水平 360° 自由转身
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sensY, -89f, 89f);  // 上顶下底自由看
            KickPitch = Mathf.Lerp(KickPitch, 0f, Time.deltaTime * 7f);
            transform.rotation = Quaternion.Euler(pitch + KickPitch, yaw, 0f);
        }

        public void CenterView()
        {
            yaw = 0f; pitch = -6f;
        }

        /// <summary>测试/演出用：直接设定视角角度。</summary>
        public void SetView(float y, float p)
        {
            yaw = y; pitch = p;
        }
    }
}
