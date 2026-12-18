using System;
using System.Collections;
using UnityEngine;

public class CameraScript : MonoBehaviour
{
	public Camera mainCamera;

	protected bool isBossInBounds = true;

	protected BossScript boss;

	protected GameObject bossHead;

	protected Transform bossHeadTransform;

	public float cameraMoveDamper = 0.1f;

	public float maxCameraSpeed = 0.4f;

	protected ParallaxObjectScript[] backgroundParralaxObjects;

	protected bool parallaxX = true;

	protected bool parallaxY = true;

	protected Vector3 lastCameraPosition;

	public tk2dSprite whiteBorder;

	private Vector3 WHITE_BORDER_POS = new Vector3(0f, 0f, -2.212f);

	protected Vector3 whiteborderScale;

	protected bool borderFadeOut;

	protected float borderFadeTime;

	protected float borderFadeCounter;

	public string[] borderImageNames;

	public GameObject blackBoxGO;

	protected float shakeDecay;

	protected float shakeIntensity;

	protected Vector3 startShakePosition;

	private bool isZoomingIn;

	private bool isZoomingHold;

	private bool isZoomingOut;

	private bool zoomOutFirst;

	private float zoomInTimer;

	private float zoomHoldTimer;

	private float zoomOutTimer;

	private float zoomInDuration;

	private float zoomHoldDuration;

	private float zoomOutDuration;

	private bool isFollowingObject;

	private Transform transformToFollow;

	private float targetZoomSize;

	private float originalCameraSize;

	private bool showBorder = true;

	private Color borderColor = Color.black;

	public GameObject[] wallBlood;

	protected float defaultDestroyTime = 3f;

	protected float currentBloodLevel;

	protected float defaultBloodIncremental = 1f;

	private bool isWaitingToReset;

	private float maxBloodDuration = 3f;

	public float nearClippingPlane { get; protected set; }

	public float cameraApsectRatio { get; protected set; }

	public float cameraBoundTop { get; protected set; }

	public float cameraBoundBottom { get; protected set; }

	public float cameraBoundRight { get; protected set; }

	public float cameraBoundLeft { get; protected set; }

	public bool isFollowingBossX { get; protected set; }

	public bool isFollowingBossY { get; protected set; }

	public float bossBoundX { get; protected set; }

	public float bossBoundY { get; protected set; }

	public bool isShaking { get; protected set; }

	private void Start()
	{
		whiteBorder.transform.localPosition = WHITE_BORDER_POS;
		whiteborderScale = whiteBorder.transform.localScale;
		isShaking = false;
		isFollowingBossX = false;
		isFollowingBossY = false;
		if (mainCamera == null)
		{
			mainCamera = base.gameObject.GetComponent<Camera>();
		}
		nearClippingPlane = mainCamera.nearClipPlane;
		cameraApsectRatio = mainCamera.aspect;
		lastCameraPosition = base.transform.position;
		blackBoxGO.SetActive(value: true);
		StageHandler.stageChangedDelegate = (StageHandler.StageChangedDelegate)Delegate.Combine(StageHandler.stageChangedDelegate, new StageHandler.StageChangedDelegate(stageChangedHandler));
		StopCoroutine("WaitAndHandleStageChange");
		StartCoroutine("WaitAndHandleStageChange");
	}

	public void SetBorderColor(Color color)
	{
		if (whiteBorder != null)
		{
			Color color2 = whiteBorder.color;
			color2.r = color.r;
			color2.g = color.g;
			color2.b = color.b;
			whiteBorder.color = color2;
		}
	}

	public void SetBorderAlpha(float alpha)
	{
		if (whiteBorder != null)
		{
			Color color = whiteBorder.color;
			color.a = alpha;
			whiteBorder.color = color;
		}
	}

	public float GetBorderAlpha()
	{
		return whiteBorder.color.a;
	}

	public void FadeBorderOut(float time)
	{
		borderFadeTime = time;
		borderFadeCounter = borderFadeTime;
		borderFadeOut = true;
	}

	public void SetBoarderImage(string name)
	{
		GHTool.SwitchImageTo(whiteBorder.gameObject, name);
	}

	private void Update()
	{
		if (boss == null)
		{
			boss = PlayScene.instance.GetBoss();
			return;
		}
		whiteBorder.transform.localScale = whiteborderScale * mainCamera.orthographicSize;
		if (borderFadeOut && borderFadeCounter > 0f)
		{
			borderFadeCounter -= Time.deltaTime;
			Color color = whiteBorder.color;
			if (borderFadeTime < 0f)
			{
				color.a = 0f;
			}
			else
			{
				color.a = borderFadeCounter / borderFadeTime;
			}
			whiteBorder.color = color;
		}
		else
		{
			borderFadeOut = false;
		}
		if (isZoomingIn)
		{
			if (zoomInTimer <= 0f)
			{
				mainCamera.orthographicSize = targetZoomSize;
				if (zoomOutFirst)
				{
					isZoomingIn = false;
					isZoomingHold = false;
				}
				else
				{
					isZoomingIn = false;
					isZoomingHold = true;
				}
				if (whiteBorder != null && showBorder)
				{
					borderColor.a = 0.85f;
					whiteBorder.color = borderColor;
				}
			}
			else
			{
				float num = (targetZoomSize - originalCameraSize) / zoomInDuration * Time.deltaTime;
				mainCamera.orthographicSize += num;
				zoomInTimer -= Time.deltaTime;
				if (whiteBorder != null && showBorder)
				{
					borderColor.a = 0.85f - zoomInTimer / zoomInDuration;
					whiteBorder.color = borderColor;
				}
			}
		}
		else if (isZoomingHold)
		{
			if (zoomHoldTimer <= 0f)
			{
				if (zoomOutFirst)
				{
					isZoomingHold = false;
					isZoomingIn = true;
				}
				else
				{
					isZoomingHold = false;
					isZoomingOut = true;
				}
				targetZoomSize = originalCameraSize;
				originalCameraSize = mainCamera.orthographicSize;
			}
			else
			{
				zoomHoldTimer -= Time.deltaTime;
			}
		}
		else if (isZoomingOut)
		{
			if (zoomOutTimer <= 0f)
			{
				isZoomingOut = false;
				isFollowingObject = false;
				mainCamera.orthographicSize = targetZoomSize;
				PlayScene.instance.FPSCamera.enabled = true;
				if (!isFollowingBossX && !isFollowingBossY)
				{
					base.transform.position = Vector3.zero;
				}
				if (whiteBorder != null && showBorder)
				{
					borderColor.a = 0f;
					whiteBorder.color = borderColor;
				}
			}
			else
			{
				float num2 = (targetZoomSize - originalCameraSize) / zoomOutDuration * Time.deltaTime;
				mainCamera.orthographicSize += num2;
				zoomOutTimer -= Time.deltaTime;
				if (zoomOutTimer <= 0f && zoomOutFirst)
				{
					isZoomingHold = true;
					isZoomingOut = false;
				}
				if (whiteBorder != null && showBorder)
				{
					borderColor.a = zoomOutTimer / zoomOutDuration;
					whiteBorder.color = borderColor;
				}
			}
		}
		if (isFollowingObject && transformToFollow != null)
		{
			Vector3 position = transformToFollow.position;
			position.z = base.transform.position.z;
			float num3 = 2f * mainCamera.orthographicSize;
			float num4 = num3 * mainCamera.aspect;
			if (position.x + num4 / 2f > cameraBoundRight)
			{
				position.x = cameraBoundRight - num4 / 2f;
			}
			if (position.x - num4 / 2f < cameraBoundLeft)
			{
				position.x = cameraBoundLeft + num4 / 2f;
			}
			if (position.y + num3 / 2f > cameraBoundTop)
			{
				position.y = cameraBoundTop - num3 / 2f;
			}
			if (position.y - num3 / 2f < cameraBoundBottom)
			{
				position.y = cameraBoundBottom + num3 / 2f;
			}
			base.transform.position = position;
		}
		else if (isFollowingBossX || isFollowingBossY)
		{
			if (bossHeadTransform == null)
			{
				bossHeadTransform = PlayScene.instance.GetBossHeadTransform();
				if (bossHeadTransform != null)
				{
					bossHead = bossHeadTransform.gameObject;
				}
			}
			if (!isBossInBounds)
			{
				Vector3 position2 = bossHeadTransform.position;
				position2.z = 0f;
				if (!isFollowingBossX)
				{
					position2.x = 0f;
				}
				if (!isFollowingBossY)
				{
					position2.y = 0f;
				}
				float num5 = 2f * mainCamera.orthographicSize;
				float num6 = num5 * mainCamera.aspect;
				if (position2.x + num6 / 2f > cameraBoundRight)
				{
					position2.x = cameraBoundRight - num6 / 2f;
				}
				if (position2.x - num6 / 2f < cameraBoundLeft)
				{
					position2.x = cameraBoundLeft + num6 / 2f;
				}
				if (position2.y + num5 / 2f > cameraBoundTop)
				{
					position2.y = cameraBoundTop - num5 / 2f;
				}
				if (position2.y - num5 / 2f < cameraBoundBottom)
				{
					position2.y = cameraBoundBottom + num5 / 2f;
				}
				Vector3 vector = position2 - base.transform.position;
				vector *= cameraMoveDamper;
				float num7 = maxCameraSpeed;
				if (PlayScene.instance.GetBoss().IsBeingDragged())
				{
					num7 *= 0.1f;
				}
				if (vector.magnitude > num7)
				{
					vector.Normalize();
					vector *= num7;
				}
				if (vector.magnitude <= 0.001f)
				{
					isBossInBounds = true;
					base.transform.position = position2;
				}
				else
				{
					base.transform.position += vector;
				}
			}
			else
			{
				Vector3 vector2 = base.transform.position - bossHeadTransform.position;
				if (Mathf.Abs(vector2.x) > bossBoundX && isFollowingBossX)
				{
					isBossInBounds = false;
				}
				if (Mathf.Abs(vector2.y) > bossBoundY && isFollowingBossY)
				{
					isBossInBounds = false;
				}
			}
		}
		Vector3 vector3 = base.transform.position - lastCameraPosition;
		startShakePosition += vector3;
		if (isShaking)
		{
			if (shakeIntensity > 0f)
			{
				Vector3 position3 = startShakePosition + UnityEngine.Random.insideUnitSphere * shakeIntensity;
				position3.z = base.transform.position.z;
				base.transform.position = position3;
				shakeIntensity -= shakeDecay;
			}
			else
			{
				StopShake();
			}
		}
		updateAllBackgroundObjects(vector3);
		lastCameraPosition = base.transform.position;
	}

	public void shakeCamera(float iShakeIntensity, float iShakeDecay)
	{
		if (!isShaking)
		{
			startShakePosition = base.transform.position;
		}
		shakeIntensity = iShakeIntensity;
		shakeDecay = iShakeDecay;
		isShaking = true;
	}

	public void StopShake()
	{
		isShaking = false;
		base.transform.position = startShakePosition;
		shakeIntensity = 0f;
		shakeDecay = 1f;
	}

	public void ZoomToTransform(float iSize, float iDuration, Transform iTransform)
	{
		ZoomToTransform(iSize, iDuration, iDuration, iDuration, iTransform, iShowBorder: true, Color.black);
	}

	public void ZoomToTransform(float iSize, float iZoomIn, float iZoomHold, float iZoomOut, Transform iTransform, bool iShowBorder, Color iBorderColor)
	{
		if (!isInZoomSequence())
		{
			PlayScene.instance.FPSCamera.enabled = false;
			showBorder = iShowBorder;
			borderColor = iBorderColor;
			isZoomingIn = true;
			isZoomingHold = false;
			isZoomingOut = false;
			zoomOutFirst = false;
			zoomInTimer = iZoomIn;
			zoomHoldTimer = iZoomHold;
			zoomOutTimer = iZoomOut;
			zoomInDuration = iZoomIn;
			zoomHoldDuration = iZoomHold;
			zoomOutDuration = iZoomOut;
			originalCameraSize = mainCamera.orthographicSize;
			targetZoomSize = iSize * mainCamera.orthographicSize;
			transformToFollow = iTransform;
			isFollowingObject = true;
		}
	}

	public void ZoomToSize(float iSize, float iZoomOutDuration, float iZoomHoldDuration, float iZoomInDuration)
	{
		showBorder = false;
		isZoomingIn = ((iSize < mainCamera.orthographicSize) ? true : false);
		isZoomingHold = ((iSize == mainCamera.orthographicSize) ? true : false);
		isZoomingOut = (zoomOutFirst = ((iSize > mainCamera.orthographicSize) ? true : false));
		zoomInTimer = iZoomInDuration;
		zoomHoldTimer = iZoomHoldDuration;
		zoomOutTimer = iZoomOutDuration;
		zoomInDuration = iZoomInDuration;
		zoomHoldDuration = iZoomHoldDuration;
		zoomOutDuration = iZoomOutDuration;
		originalCameraSize = mainCamera.orthographicSize;
		targetZoomSize = iSize * mainCamera.orthographicSize;
		isFollowingObject = false;
	}

	public bool isInZoomSequence()
	{
		return isZoomingIn || isZoomingHold || isZoomingOut;
	}

	public void AddScreenBlood()
	{
		AddScreenBlood(defaultBloodIncremental);
	}

	private IEnumerator ResetBloodLevelSoon()
	{
		isWaitingToReset = true;
		yield return new WaitForSeconds(maxBloodDuration);
		currentBloodLevel = 0f;
		isWaitingToReset = false;
	}

	public void AddScreenBlood(float iIncremental)
	{
		if (!GameModel.instance.CanDoBlood())
		{
			return;
		}
		currentBloodLevel += iIncremental;
		bool flag = false;
		float value = UnityEngine.Random.value;
		if (!(currentBloodLevel < 5f))
		{
			if (currentBloodLevel < 10f)
			{
				if ((double)value < 0.2)
				{
					flag = true;
				}
			}
			else
			{
				if ((double)value < 0.6)
				{
					flag = true;
				}
				if (!isWaitingToReset)
				{
					StartCoroutine(ResetBloodLevelSoon());
				}
			}
		}
		if (flag)
		{
			BossScript currentBoss = PlayScene.instance.GetCurrentBoss();
			if (currentBoss == null)
			{
				CreateBlood();
				return;
			}
			float num = 1.1f;
			float num2 = UnityEngine.Random.Range(0f - num, num);
			float num3 = UnityEngine.Random.Range(0f - num, num);
			num2 *= Mathf.Abs(num2);
			num3 *= Mathf.Abs(num3);
			float x = num2 + currentBoss.headTransform.position.x;
			float y = num3 + currentBoss.headTransform.position.y;
			float idestroyTime = UnityEngine.Random.Range(3, 10);
			CreateBlood(new Vector3(x, y, nearClippingPlane), idestroyTime);
		}
	}

	private void CreateBlood()
	{
		CreateBlood(new Vector3(cameraApsectRatio * UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), nearClippingPlane), defaultDestroyTime);
	}

	private void CreateBlood(float idestroyTime)
	{
		CreateBlood(new Vector3(cameraApsectRatio * UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), nearClippingPlane), idestroyTime);
	}

	private void CreateBlood(Vector3 iPosition)
	{
		CreateBlood(iPosition, defaultDestroyTime);
	}

	private void CreateBlood(Vector3 iPosition, float idestroyTime)
	{
		if (!GameModel.IsRatedR() && wallBlood.Length <= 0)
		{
			return;
		}
		GameObject gameObject = null;
		int num = UnityEngine.Random.Range(0, wallBlood.Length);
		if (!(wallBlood[num] != null))
		{
			return;
		}
		gameObject = PlayScene.instance.InstantiateManagedGO(wallBlood[num], GHConst.POS_OFF_SCREEN, Quaternion.identity);
		if (gameObject != null)
		{
			float num2 = UnityEngine.Random.Range(0.5f, 2f);
			Transform transform = gameObject.transform;
			transform.parent = base.transform;
			transform.localScale = new Vector3(num2, num2, 1f);
			transform.Rotate(Vector3.forward, UnityEngine.Random.Range(0f, 360f));
			transform.position = new Vector3(iPosition.x, iPosition.y, nearClippingPlane);
			AutoDestroyObject autoDestroyObject = gameObject.AddComponent<AutoDestroyObject>();
			if (autoDestroyObject != null)
			{
				autoDestroyObject.destroyTime = idestroyTime;
				autoDestroyObject.fadeOut = true;
				autoDestroyObject.fadeOutTime = 1f;
			}
		}
	}

	public void AddRemainsToCamera(GameObject remainsPrefab, Vector3 iPosition, float randomPosition, Quaternion iRotation, float randomRotation, Vector3 iScale, float randomScale)
	{
		iPosition = new Vector3(UnityEngine.Random.Range(0f - randomPosition, randomPosition) + iPosition.x, UnityEngine.Random.Range(0f - randomPosition, randomPosition) + iPosition.y, iPosition.z);
		iScale += UnityEngine.Random.Range(0f - randomScale, randomScale) * Vector3.one;
		iRotation *= Quaternion.AngleAxis(UnityEngine.Random.Range(0f - randomRotation, randomRotation), Vector3.forward);
		AddRemainsToCamera(remainsPrefab, iPosition, iRotation, iScale);
	}

	public void AddRemainsToCamera(GameObject remainsPrefab, Vector3 iPosition, Quaternion iRotation, Vector3 iScale)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(remainsPrefab, iPosition, iRotation);
		gameObject.transform.parent = base.transform;
		gameObject.transform.position = new Vector3(iPosition.x, iPosition.y, nearClippingPlane);
		gameObject.transform.localScale = iScale;
		AutoDestroyObject autoDestroyObject = null;
		autoDestroyObject = gameObject.GetComponent<AutoDestroyObject>();
		if (autoDestroyObject == null)
		{
			Debug.LogWarning("Remains added to camera with no destroy script, attempting to add");
			autoDestroyObject = gameObject.AddComponent<AutoDestroyObject>();
			if (autoDestroyObject != null)
			{
				autoDestroyObject.destroyTime = 1f;
				autoDestroyObject.fadeOut = true;
				autoDestroyObject.fadeOutTime = 1f;
			}
			else
			{
				Debug.LogError("Remains added to camera with no destroy script, failed to add AutoDestroyScript to remains");
			}
		}
	}

	public void AddRemainsToCamera(GameObject instantiatedRemains)
	{
		instantiatedRemains.transform.parent = base.transform;
		instantiatedRemains.transform.position = new Vector3(instantiatedRemains.transform.position.x, instantiatedRemains.transform.position.y, nearClippingPlane);
		AutoDestroyObject autoDestroyObject = null;
		autoDestroyObject = instantiatedRemains.GetComponent<AutoDestroyObject>();
		if (autoDestroyObject == null)
		{
			Debug.LogWarning("Remains added to camera with no destroy script, attempting to add");
			autoDestroyObject = instantiatedRemains.AddComponent<AutoDestroyObject>();
			if (autoDestroyObject != null)
			{
				autoDestroyObject.destroyTime = 1f;
				autoDestroyObject.fadeOut = true;
				autoDestroyObject.fadeOutTime = 1f;
			}
			else
			{
				Debug.LogError("Remains added to camera with no destroy script, failed to add AutoDestroyScript to remains");
			}
		}
	}

	protected void updateAllBackgroundObjects(Vector3 cameraDisplacement)
	{
		if (!parallaxX)
		{
			cameraDisplacement.x = 0f;
		}
		if (!parallaxY)
		{
			cameraDisplacement.y = 0f;
		}
		if (backgroundParralaxObjects != null && backgroundParralaxObjects.Length > 0)
		{
			ParallaxObjectScript[] array = backgroundParralaxObjects;
			foreach (ParallaxObjectScript parallaxObjectScript in array)
			{
				parallaxObjectScript.updateCameraMove(cameraDisplacement);
			}
		}
	}

	protected void stageChangedHandler(StageID newStage)
	{
		StopCoroutine("WaitAndHandleStageChange");
		StartCoroutine("WaitAndHandleStageChange");
	}

	protected IEnumerator WaitAndHandleStageChange()
	{
		yield return new WaitForSeconds(0.5f);
		backgroundParralaxObjects = null;
		lastCameraPosition = Vector3.zero;
		cameraBoundTop = mainCamera.orthographicSize;
		cameraBoundBottom = 0f - cameraBoundTop;
		cameraBoundRight = cameraBoundTop * mainCamera.aspect;
		cameraBoundLeft = 0f - cameraBoundRight;
		bossBoundX = 9999f;
		bossBoundY = 9999f;
		StageScript currentStage = PlayScene.instance.GetCurrentStage();
		if (currentStage != null)
		{
			CameraFollowScript component = currentStage.gameObject.GetComponent<CameraFollowScript>();
			if (component != null)
			{
				if (component.followX)
				{
					cameraBoundRight = component.maxX;
					cameraBoundLeft = component.minX;
					isFollowingBossX = true;
				}
				if (component.followY)
				{
					cameraBoundTop = component.maxY;
					cameraBoundBottom = component.minY;
					isFollowingBossY = true;
				}
				bossBoundX = component.bossBoundX;
				bossBoundY = component.bossBoundY;
				backgroundParralaxObjects = component.backgroundParralaxObjects;
				parallaxX = component.parallaxX;
				parallaxY = component.parallaxY;
			}
		}
		lastCameraPosition = Vector3.zero;
	}
}
