using System;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

public class GHPluginHandler : MonoBehaviour
{
	[method: MethodImpl(32)]
	public static event Action<string> photoChooserSucceededEvent;

	[method: MethodImpl(32)]
	public static event Action<string> cameraPhotoSucceededEvent;

	[method: MethodImpl(32)]
	public static event Action photoChooserFailedEvent;

	[method: MethodImpl(32)]
	public static event Action cameraPhotoFailedEvent;

	public void photoChooserSucceeded(string path)
	{
		if (GHPluginHandler.photoChooserSucceededEvent != null && File.Exists(path))
		{
			GHPluginHandler.photoChooserSucceededEvent(path);
		}
	}

	public void cameraPhotoSucceeded(string path)
	{
		if (GHPluginHandler.cameraPhotoSucceededEvent != null && File.Exists(path))
		{
			GHPluginHandler.cameraPhotoSucceededEvent(path);
		}
	}

	public void photoChooserFailed()
	{
		if (GHPluginHandler.photoChooserFailedEvent != null)
		{
			GHPluginHandler.photoChooserFailedEvent();
		}
	}

	public void cameraPhotoFailed()
	{
		if (GHPluginHandler.cameraPhotoFailedEvent != null)
		{
			GHPluginHandler.cameraPhotoFailedEvent();
		}
	}
}
