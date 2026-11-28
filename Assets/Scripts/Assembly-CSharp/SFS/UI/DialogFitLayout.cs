using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SFS.UI
{
	// 竖屏适配：PC 横屏弹窗根面板（居中、固定大宽）在竖屏下超出屏幕宽度时，等比缩进，
	// 避免横排按钮被裁切、面板溢出屏幕。只缩不放；不改变子布局。
	// 跨所有 Canvas 扫描；弹窗多为延迟打开，协程轮询覆盖菜单出现时机。
	public class DialogFitLayout : MonoBehaviour
	{
		private Canvas rootCanvas;
		private Vector2Int lastScreen;
		private readonly HashSet<RectTransform> fitted = new HashSet<RectTransform>();

		private void Start()
		{
			rootCanvas = GetComponentInParent<Canvas>();
			if (rootCanvas == null)
			{
				rootCanvas = FindObjectOfType<Canvas>();
			}
			StartCoroutine(PollFit());
		}

		private IEnumerator PollFit()
		{
			while (true)
			{
				FitAll();
				yield return new WaitForSeconds(0.25f);
			}
		}

		private void Update()
		{
			if (Screen.width != lastScreen.x || Screen.height != lastScreen.y)
			{
				lastScreen = new Vector2Int(Screen.width, Screen.height);
				fitted.Clear();
				FitAll();
			}
		}

		private void FitAll()
		{
			HashSet<RectTransform> seen = new HashSet<RectTransform>();
			Canvas[] canvases = Resources.FindObjectsOfTypeAll<Canvas>();
			foreach (Canvas canvas in canvases)
			{
				if (canvas == null || !canvas.gameObject.scene.IsValid())
				{
					continue;
				}
				RectTransform[] children = canvas.GetComponentsInChildren<RectTransform>(true);
				foreach (RectTransform rt in children)
				{
					if (rt != null && seen.Add(rt) && IsDialogRoot(rt))
					{
						FitOne(rt);
					}
				}
			}
		}

		// 居中固定大宽的弹窗根；父级若已是同类根则跳过，避免嵌套二次缩放
		private bool IsDialogRoot(RectTransform rt)
		{
			if (rt == null || !rt.gameObject.activeInHierarchy)
			{
				return false;
			}
			bool centered = Mathf.Approximately(rt.anchorMin.x, 0.5f) && Mathf.Approximately(rt.anchorMax.x, 0.5f)
				&& Mathf.Approximately(rt.anchorMin.y, 0.5f) && Mathf.Approximately(rt.anchorMax.y, 0.5f);
			// 宽≥1000 且高≥300，过滤装配界面里被文字撑开的扁条标签
			if (!centered || rt.sizeDelta.x < 1000f || rt.sizeDelta.y < 300f)
			{
				return false;
			}
			RectTransform parent = rt.parent as RectTransform;
			if (parent != null && IsDialogRoot(parent))
			{
				return false;
			}
			return true;
		}

		private void FitOne(RectTransform rt)
		{
			Vector3[] corners = new Vector3[4];
			rt.GetWorldCorners(corners);
			float width = corners[3].x - corners[0].x;
			float screenWidth = ScreenWidthWorld();
			if (width <= 0.001f || screenWidth <= 0.001f)
			{
				return;
			}
			float maxWidth = screenWidth * 0.96f;
			if (width > maxWidth)
			{
				float scale = maxWidth / width;
				Vector3 ls = rt.localScale;
				float next = Mathf.Min(ls.x, scale); // 只缩不放
				rt.localScale = new Vector3(next, next, ls.z);
				fitted.Add(rt);
			}
		}

		private float ScreenWidthWorld()
		{
			if (rootCanvas != null)
			{
				RectTransform crt = rootCanvas.transform as RectTransform;
				if (crt != null)
				{
					Vector3[] corners = new Vector3[4];
					crt.GetWorldCorners(corners);
					return corners[3].x - corners[0].x;
				}
			}
			return Screen.width;
		}
	}
}
