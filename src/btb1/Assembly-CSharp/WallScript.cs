using UnityEngine;

public class WallScript : MonoBehaviour
{
	public AudioClip SOUND_HIT_WALL;

	public AudioClip SOUND_HIT_WALL2;

	private float attackCoolDown;

	public float ypos = 6.5f;

	private void Start()
	{
	}

	private void Update()
	{
	}

	private void FixedUpdate()
	{
		updateCoolDown();
	}

	private void OnCollisionEnter(Collision collision)
	{
		if (!(collision.gameObject.tag == "BodyPart"))
		{
			return;
		}
		BodyPart component = collision.gameObject.GetComponent<BodyPart>();
		float sqrMagnitude = collision.relativeVelocity.sqrMagnitude;
		if (sqrMagnitude < 170f || isInCoolDown() || (component.bodyPartType != 0 && component.bodyPartType != BodyPartType.Body))
		{
			return;
		}
		attackCoolDown = 0.5f;
		float num = sqrMagnitude * 0.01f;
		if (num > 3f)
		{
			new MessageAttackBoss(component, 1f, WeaponType.None, WoundType.Bruise, 0.5f, 0f);
			if ((double)Random.value < 0.5)
			{
				GHUtility.PlaySound(Sound.soundPunch1, 0.25f);
			}
			else
			{
				GHUtility.PlaySound(Sound.soundPunch2, 0.25f);
			}
		}
	}

	private void updateCoolDown()
	{
		if (attackCoolDown < 0f)
		{
			attackCoolDown = 0f;
		}
		else if (attackCoolDown > 0f)
		{
			attackCoolDown -= Time.fixedDeltaTime;
		}
	}

	public bool isInCoolDown()
	{
		bool result = false;
		if (attackCoolDown > 0f)
		{
			result = true;
		}
		return result;
	}

	private void playRandomHitWallSound(float volume)
	{
		if ((double)Random.value > 0.5)
		{
			base.audio.PlayOneShot(SOUND_HIT_WALL, volume);
		}
		else
		{
			base.audio.PlayOneShot(SOUND_HIT_WALL2, volume);
		}
	}
}
