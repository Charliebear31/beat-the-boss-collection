using System.Collections;
using UnityEngine;

public class AudioCollideScript : MonoBehaviour
{
	private const float SLOW_UPDATE_FREQUENCY = 5f;

	public float volume = 1f;

	public string[] collideObjectName;

	public AudioClip collideSound;

	public int canCollideTimesUntilDragging = -1;

	public bool draggingResetsCollideCount = true;

	public GameObject dragger;

	public bool canCollideWithSameType;

	public float soundCoolDown = 0.3f;

	public float minVelocity = 2f;

	public bool needToBeDraggedToMakeSound;

	private int currentRemainCollide;

	private float currentCoolDownTimer;

	private float SLOW_DELTA;

	private void Start()
	{
		currentRemainCollide = canCollideTimesUntilDragging;
		StartCoroutine(SlowUpdateIEnum(5f));
		SLOW_DELTA = 0.2f;
	}

	private IEnumerator SlowUpdateIEnum(float frequency)
	{
		while (base.gameObject.active)
		{
			SlowUpdate();
			yield return new WaitForSeconds(SLOW_DELTA);
		}
	}

	private void SlowUpdate()
	{
		GameObject gameObject = dragger;
		if (gameObject == null)
		{
			gameObject = base.gameObject;
		}
		if (draggingResetsCollideCount)
		{
			GHDraggableObject component = gameObject.GetComponent<GHDraggableObject>();
			if (component != null && component.isBeingDragged)
			{
				currentRemainCollide = canCollideTimesUntilDragging;
			}
		}
		if (currentCoolDownTimer > 0f)
		{
			currentCoolDownTimer -= SLOW_DELTA;
		}
	}

	private void OnCollisionEnter(Collision collision)
	{
		if (currentRemainCollide == 0 || currentCoolDownTimer > 0f)
		{
			return;
		}
		bool flag = false;
		if (collideObjectName.Length != 0)
		{
			for (int i = 0; i < collideObjectName.Length; i++)
			{
				if (collision.gameObject.name.Equals(collideObjectName[i]))
				{
					flag = true;
					break;
				}
			}
		}
		else
		{
			flag = true;
			if (!canCollideWithSameType && collision.gameObject.name == base.gameObject.name)
			{
				flag = false;
			}
		}
		if (collision.relativeVelocity.sqrMagnitude < minVelocity)
		{
			flag = false;
		}
		if (needToBeDraggedToMakeSound)
		{
			GameObject gameObject = dragger;
			if (gameObject == null)
			{
				gameObject = base.gameObject;
			}
			GHDraggableObject component = gameObject.GetComponent<GHDraggableObject>();
			if (component != null && !component.isBeingDragged)
			{
				flag = false;
			}
		}
		if (flag)
		{
			currentRemainCollide--;
			currentCoolDownTimer = soundCoolDown;
			GHUtility.PlaySound(collideSound, base.transform.position, volume);
		}
	}
}
