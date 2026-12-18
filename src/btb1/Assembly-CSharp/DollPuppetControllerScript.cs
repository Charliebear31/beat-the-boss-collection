using UnityEngine;

public class DollPuppetControllerScript : MonoBehaviour
{
	private double updateTime = 0.02;

	private double timestamp;

	private bool directionflag;

	public bool isLastDollFlag;

	public bool isAliveFlag;

	public GameObject DollMaster;

	public GameObject jumpTarget;

	public float jumpTime = 1f;

	private double Jumptimestamp;

	public int jumpFource = 500;

	public int jumpForwardForce = 500;

	public int jumpMultitude = 5;

	public int jumpRadius = 1;

	private double activatetimestamp;

	private double activatetime = 5.0;

	private bool collidedFlag;

	public GameObject finalPiece;

	private bool doneActivate;

	public GameObject DollActivatePS;

	public GameObject secondSprite;

	private void Awake()
	{
		Jumptimestamp = Time.time;
		activatetimestamp = Time.time;
	}

	private void Start()
	{
	}

	private void Update()
	{
		if (isLastDollFlag && !doneActivate && (double)Time.fixedTime - activatetimestamp > activatetime)
		{
			doneActivate = true;
			DollMaster.GetComponent<DollMasterControllerScript>().ActivateDolls();
			DollMaster.GetComponent<DollMasterControllerScript>().AddLastPiece(base.gameObject);
		}
		if (!isAliveFlag)
		{
			return;
		}
		if ((double)Time.fixedTime - Jumptimestamp > (double)jumpTime)
		{
			Jumptimestamp = Time.time;
			if (directionflag)
			{
				base.gameObject.GetComponent<Rigidbody>().AddForce(jumpForwardForce, 0f, 0f);
				base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpFource, 0f);
			}
			else
			{
				base.gameObject.GetComponent<Rigidbody>().AddForce(-jumpForwardForce, 0f, 0f);
				base.gameObject.GetComponent<Rigidbody>().AddForce(0f, jumpFource, 0f);
			}
		}
		if ((double)Time.fixedTime - timestamp > updateTime)
		{
			timestamp = Time.time;
			if (jumpTarget == null)
			{
				jumpTarget = DollMaster.gameObject;
			}
			if (jumpTarget.transform.position.x > base.transform.position.x && !directionflag)
			{
				Vector3 localScale = base.transform.localScale;
				localScale.x *= -1f;
				base.transform.localScale = localScale;
				directionflag = true;
			}
			else if (jumpTarget.transform.position.x < base.transform.position.x && directionflag)
			{
				Vector3 localScale2 = base.transform.localScale;
				localScale2.x *= -1f;
				base.transform.localScale = localScale2;
				directionflag = false;
			}
			Quaternion rotation = Quaternion.LookRotation(jumpTarget.transform.position, new Vector3(0f, 0f, -1f));
			rotation.x = 0f;
			rotation.y = 0f;
			base.transform.rotation = rotation;
		}
	}

	protected void OnTriggerEnter(Collider icollider)
	{
		if ((collidedFlag && isAliveFlag) || !isAliveFlag || !(icollider.gameObject == jumpTarget) || collidedFlag)
		{
			return;
		}
		collidedFlag = true;
		if (DollActivatePS != null)
		{
			GameObject gameObject = Object.Instantiate(DollActivatePS, jumpTarget.transform.position, Quaternion.identity) as GameObject;
		}
		if (DollMaster != null)
		{
			DollMaster.GetComponent<DollMasterControllerScript>().updateRegroup(base.gameObject);
		}
		else
		{
			if (finalPiece != null)
			{
				GameObject gameObject2 = Object.Instantiate(finalPiece, jumpTarget.transform.position, Quaternion.identity) as GameObject;
			}
			Object.Destroy(jumpTarget.gameObject);
		}
		Object.Destroy(base.gameObject);
	}
}
