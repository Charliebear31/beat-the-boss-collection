using UnityEngine;

public class HighSchoolLeftSpeakerScript : HighSchoolSpeakerScript
{
	protected override void DestroyWorkingSpeaker()
	{
		base.DestroyWorkingSpeaker();
		base.transform.rotation = Quaternion.identity;
		HingeJoint component = GetComponent<HingeJoint>();
		JointLimits limits = component.limits;
		limits.max = 90f;
		limits.min = -90f;
		JointSpring spring = component.spring;
		spring.damper = 0.1f;
		component.limits = limits;
		component.spring = spring;
		SphereCollider component2 = GetComponent<SphereCollider>();
		Vector3 center = component2.center;
		center.y = -0.23f;
		component2.center = center;
		Vector3 position = soundWaveTran.position;
		position.y -= 0.45f;
		soundWaveTran.position = position;
		base.gameObject.layer = 14;
	}
}
