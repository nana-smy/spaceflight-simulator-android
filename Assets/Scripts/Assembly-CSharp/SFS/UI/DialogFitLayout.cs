using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SFS.UI
{
	// 竖屏适配：PC 横屏弹窗根面板（居中、固定大宽）在竖屏下超出屏幕宽度时，等比缩进，
	// 避免横排按钮被裁切、面板溢出屏幕。只缩不放；不改变子布局。
	//
	// 关键：结算类菜单打开时 Time.timeScale = 0（Screen_Menu.PauseWhileOpen），
	// 任何基于 WaitForSeconds 的协程都会被冻结，永远轮询不到下一轮。
	// 因此这里必须用 Update 驱动（Update 不受 timeScale 影响），并用 unscaledTime 限频。
	public class DialogFitLayout : MonoBehaviour
	{
		private Vector2Int lastScreen;
		private string cachedScene;
		private readonly List<RectTransform> roots = new List<RectTransform>();
		private readonly Dictionary<RectTransform, Vector3> baseScale = new Dictionary<RectTransform, Vector3>();
		private float nextScanTime;
		private bool loggedOnce;

		private void Start()
		{
			cachedScene = SceneManager.GetActiveScene().name;
			lastScreen = new Vector2Int(Screen.width, Screen.height);
			RebuildCache();
		}

		private void Update()
		{
			bool screenChanged = Screen.width != lastScreen.x || Screen.height != lastScreen.y;
			string activeScene = SceneManager.GetActiveScene().name;
			if (screenChanged || activeScene != cachedScene)
			{
				lastScreen = new Vector2Int(Screen.width, Screen.height);
				cachedScene = activeScene;
				RestoreBase();
				RebuildCache();
			}
			if (Time.unscaledTime >= nextScanTime)
			{
				nextScanTime = Time.unscaledTime + 0.15f;
				ApplyFit();
			}
		}

		private void RestoreBase()
		{
			foreach (KeyValuePair<RectTransform, Vector3> kv in baseScale)
			{
				if (kv.Key != null)
				{
					kv.Key.localScale = kv.Value;
				}
			}
		}

		private void RebuildCache()
		{
			roots.Clear();
			Canvas[] canvases = Resources.FindObjectsOfTypeAll<Canvas>();
			foreach (Canvas canvas in canvases)
			{
				if (canvas == null || !canvas.gameObject.scene.IsValid())
				{
					continue;
				}
				RectTransform[] all = canvas.GetComponentsInChildren<RectTransform>(true);
				foreach (RectTransform rt in all)
				{
					if (rt != null && IsDialogRoot(rt))
					{
						roots.Add(rt);
						if (!baseScale.ContainsKey(rt))
						{
							baseScale[rt] = rt.localScale;
						}
					}
				}
			}
			Debug.Log("[DialogFit] 场景=" + cachedScene + " 命中弹窗根=" + roots.Count);
		}

		// 居中固定大宽的弹窗根；父级若已是同类根则跳过，避免嵌套二次缩放
		private bool IsDialogRoot(RectTransform rt)
		{
			bool centered = Mathf.Approximately(rt.anchorMin.x, 0.5f) && Mathf.Approximately(rt.anchorMax.x, 0.5f)
				&& Mathf.Approximately(rt.anchorMin.y, 0.5f) && Mathf.Approximately(rt.anchorMax.y, 0.5f);
			// 宽≥1000 且高≥300，过滤装配界面里被文字撑开的扁条标签
			if (!centered || rt.sizeDelta.x < 1000f || rt.sizeDelta.y < 300f)
			{
				return false;
			}
			RectTransform parent = rt.parent as RectTransform;
			if (parent != null && IsSameKind(parent))
			{
				return false;
			}
			return true;
		}

		private bool IsSameKind(RectTransform rt)
		{
			bool centered = Mathf.Approximately(rt.anchorMin.x, 0.5f) && Mathf.Approximately(rt.anchorMax.x, 0.5f)
				&& Mathf.Approximately(rt.anchorMin.y, 0.5f) && Mathf.Approximately(rt.anchorMax.y, 0.5f);
			return centered && rt.sizeDelta.x >= 1000f && rt.sizeDelta.y >= 300f;
		}

		private void ApplyFit()
		{
			float limitPixels = Screen.width * 0.96f;
			for (int i = 0; i < roots.Count; i++)
			{
				RectTransform rt = roots[i];
				if (rt == null || !rt.gameObject.activeInHierarchy)
				{
					continue;
				}
				FitOne(rt, limitPixels);
			}
		}

		private void FitOne(RectTransform rt, float limitPixels)
		{
			Vector3 b;
			if (!baseScale.TryGetValue(rt, out b) || b.x <= 0.0001f)
			{
				b = rt.localScale;
				baseScale[rt] = b;
			}
			if (b.x <= 0.0001f)
			{
				b.x = 1f;
			}
			// 基准尺寸换算成屏幕像素：rect.width 为 canvas 单位，×基准缩放×Canvas.scaleFactor
			Canvas canvas = rt.rootCanvas;
			float canvasScale = (canvas != null) ? canvas.scaleFactor : 1f;
			float pixelWidth = rt.rect.width * b.x * canvasScale;
			if (pixelWidth <= 0.001f || limitPixels <= 0.001f)
			{
				return;
			}
			if (pixelWidth > limitPixels)
			{
				float k = limitPixels / pixelWidth;
				float ratioY = (b.x > 0.0001f) ? (b.y / b.x) : 1f;
				rt.localScale = new Vector3(b.x * k, b.x * k * ratioY, b.z);
				if (!loggedOnce)
				{
					loggedOnce = true;
					Debug.Log("[DialogFit] 首次适配生效 " + rt.name + " 像素宽=" + pixelWidth.ToString("0")
						+ " 限宽=" + limitPixels.ToString("0") + " 缩放=" + k.ToString("0.000"));
				}
			}
		}
	}
}
