using System;
using System.Collections.Generic;
using BitmapFont;
using LWF;
using LWF.CombinedMeshRenderer;
using LWF.DrawMeshRenderer;
using LWF.UnityRenderer;
using UnityEngine;

public class LWFObject : MonoBehaviour
{
	public global::LWF.LWF lwf;

	public LWF.UnityRenderer.Factory factory;

	public string lwfName;

	public bool isAlive;

	protected Func<RendererFactoryArguments, LWF.UnityRenderer.Factory> rendererFactoryConstructor;

	protected bool callUpdate;

	protected bool useCombinedMeshRenderer;

	protected List<Action<LWFObject>> lwfLoadCallbacks;

	protected List<Action<LWFObject>> lwfDestroyCallbacks;

	protected int activateCount = 1;

	protected int resumeCount = 1;

	public LWFObject()
	{
		useCombinedMeshRenderer = true;
		isAlive = true;
		lwfLoadCallbacks = new List<Action<LWFObject>>();
		lwfDestroyCallbacks = new List<Action<LWFObject>>();
	}

	public virtual void OnDestroy()
	{
		isAlive = false;
		lwfDestroyCallbacks.ForEach(delegate(Action<LWFObject> c)
		{
			c(this);
		});
		lwfDestroyCallbacks = null;
		if (lwfName != null)
		{
			if (lwf != null)
			{
				lwf.Destroy();
				lwf = null;
			}
			if (factory != null)
			{
				factory.Destruct();
				factory = null;
			}
			LWF.UnityRenderer.ResourceCache.SharedInstance().UnloadLWFData(lwfName);
		}
	}

	public void SetRendererFactoryConstructor(Func<RendererFactoryArguments, LWF.UnityRenderer.Factory> c)
	{
		rendererFactoryConstructor = c;
	}

	public void UseCombinedMeshRenderer()
	{
		useCombinedMeshRenderer = true;
	}

	public void UseDrawMeshRenderer()
	{
		useCombinedMeshRenderer = false;
	}

	public void SetAutoUpdate(bool autoUpdate)
	{
		callUpdate = autoUpdate;
	}

	public virtual bool Load(string path, string texturePrefix = "", string fontPrefix = "", float zOffset = 0f, float zRate = 1f, int renderQueueOffset = 0, Camera camera = null, bool autoUpdate = true, Func<LWF.Data, bool> lwfDataCallback = null, Action<LWFObject> lwfLoadCallback = null, Action<LWFObject> lwfDestroyCallback = null, Func<string, byte[]> lwfDataLoader = null, Func<string, Texture2D> textureLoader = null, Action<Texture2D> textureUnloader = null)
	{
		lwfName = path;
		callUpdate = autoUpdate;
		if (camera == null)
		{
			camera = Camera.main;
		}
		if (lwfLoadCallback != null)
		{
			lwfLoadCallbacks.Add(lwfLoadCallback);
		}
		if (lwfDestroyCallback != null)
		{
			lwfDestroyCallbacks.Add(lwfDestroyCallback);
		}
		LWF.Data data = LWF.UnityRenderer.ResourceCache.SharedInstance().LoadLWFData(lwfName, lwfDataLoader);
		if (data == null || !data.Check())
		{
			return false;
		}
		if (lwfDataCallback != null && !lwfDataCallback(data))
		{
			return false;
		}
		if (rendererFactoryConstructor != null)
		{
			RendererFactoryArguments arg = new RendererFactoryArguments(data, base.gameObject, zOffset, zRate, renderQueueOffset, camera, texturePrefix, fontPrefix, textureLoader, textureUnloader);
			factory = rendererFactoryConstructor(arg);
		}
		else if (useCombinedMeshRenderer && data.textures.Length == 1)
		{
			factory = new LWF.CombinedMeshRenderer.Factory(data, base.gameObject, zOffset, zRate, renderQueueOffset, camera, texturePrefix, fontPrefix, textureLoader, textureUnloader);
		}
		else
		{
			factory = new LWF.DrawMeshRenderer.Factory(data, base.gameObject, zOffset, zRate, renderQueueOffset, camera, texturePrefix, fontPrefix, textureLoader, textureUnloader);
		}
		lwf = new global::LWF.LWF(data, factory);
		OnLoad();
		return true;
	}

	public void AddLoadCallback(Action<LWFObject> lwfLoadCallback)
	{
		if (lwf != null)
		{
			lwfLoadCallback(this);
		}
		else
		{
			lwfLoadCallbacks.Add(lwfLoadCallback);
		}
	}

	public void AddDestroyCallback(Action<LWFObject> lwfDestroyCallback)
	{
		lwfDestroyCallbacks.Add(lwfDestroyCallback);
	}

	public virtual void OnLoad()
	{
		lwfLoadCallbacks.ForEach(delegate(Action<LWFObject> c)
		{
			c(this);
		});
		lwfLoadCallbacks = null;
	}

	public string GetRendererName()
	{
		return (factory != null) ? factory.GetType().FullName : null;
	}

	public virtual void FitForHeight(int stageHeight)
	{
		AddLoadCallback(delegate
		{
			lwf.FitForHeight(stageHeight);
		});
	}

	public virtual void FitForWidth(int stageWidth)
	{
		AddLoadCallback(delegate
		{
			lwf.FitForWidth(stageWidth);
		});
	}

	public virtual void ScaleForHeight(int stageHeight)
	{
		AddLoadCallback(delegate
		{
			lwf.ScaleForHeight(stageHeight);
		});
	}

	public virtual void ScaleForWidth(int stageWidth)
	{
		AddLoadCallback(delegate
		{
			lwf.ScaleForWidth(stageWidth);
		});
	}

	public virtual void UpdateLWF(float tick, int pointX = int.MinValue, int pointY = int.MinValue, bool press = false, bool release = false)
	{
		if (lwf == null)
		{
			return;
		}
		if (lwf.interactive)
		{
			if (pointX != int.MinValue && pointY != int.MinValue)
			{
				lwf.InputPoint(pointX, pointY);
				if (lwf == null)
				{
					return;
				}
			}
			if (press)
			{
				lwf.InputPress();
				if (lwf == null)
				{
					return;
				}
			}
			if (release)
			{
				lwf.InputRelease();
			}
		}
		if (lwf != null)
		{
			if (resumeCount > 0)
			{
				lwf.Exec(tick);
			}
			if (lwf != null)
			{
				lwf.Render();
			}
		}
	}

	public virtual void Update()
	{
		if (!callUpdate || lwf == null)
		{
			return;
		}
		int pointX = int.MinValue;
		int pointY = int.MinValue;
		bool press = false;
		bool release = false;
		if (lwf.interactive)
		{
			bool button = Input.GetButton("Fire1");
			press = Input.GetButtonDown("Fire1");
			release = Input.GetButtonUp("Fire1");
			if (button)
			{
				Vector3 mousePosition = Input.mousePosition;
				Vector3 point = factory.camera.ScreenToWorldPoint(mousePosition);
				Vector3 vector = base.gameObject.transform.worldToLocalMatrix.MultiplyPoint(point);
				pointX = (int)vector.x;
				pointY = -(int)vector.y;
			}
		}
		UpdateLWF(Time.deltaTime, pointX, pointY, press, release);
	}

	public void SetText(string instanceName, string textName, string text)
	{
		AddLoadCallback(delegate
		{
			lwf.SetText(instanceName + "." + textName, text);
		});
	}

	public void SetText(string textName, string text)
	{
		AddLoadCallback(delegate
		{
			lwf.SetText(textName, text);
		});
	}

	public string GetText(string instanceName, string textName)
	{
		if (lwf == null)
		{
			return null;
		}
		return lwf.GetText(instanceName + "." + textName);
	}

	public string GetText(string textName)
	{
		if (lwf == null)
		{
			return null;
		}
		return lwf.GetText(textName);
	}

	public Vector3 WorldToLWFPoint(Vector3 worldPoint)
	{
		return factory.WorldToLWFPoint(lwf, worldPoint);
	}

	public Vector3 ScreenToLWFPoint(Vector3 screenPoint)
	{
		Camera camera = factory.camera;
		Vector3 worldPoint = camera.ScreenToWorldPoint(screenPoint);
		return WorldToLWFPoint(worldPoint);
	}

	public void AttachLWF(string instanceName, LWFObject lwfObject, string attachName, int attachDepth = -1, bool reorder = false, Action<LWFObject> attachHandler = null, Func<LWFObject, bool> detachHandler = null)
	{
		AddLoadCallback(delegate
		{
			lwfObject.AddLoadCallback(delegate
			{
				AddMovieLoadHandler(instanceName, delegate(Movie m)
				{
					m.AttachLWF(lwfObject.lwf, attachName, attachDepth, reorder, delegate
					{
						if (detachHandler == null)
						{
							if (lwfObject.isAlive)
							{
								UnityEngine.Object.Destroy(lwfObject.gameObject);
							}
						}
						else if (detachHandler(lwfObject) && lwfObject.isAlive)
						{
							UnityEngine.Object.Destroy(lwfObject.gameObject);
						}
					});
					if (attachHandler != null)
					{
						attachHandler(lwfObject);
					}
				});
				lwfObject.callUpdate = false;
				Transform transform = lwfObject.gameObject.transform;
				transform.parent = base.gameObject.transform;
				transform.localPosition = Vector3.zero;
				transform.localRotation = Quaternion.identity;
				transform.localScale = Vector3.one;
			});
		});
	}

	public void DetachLWF(string instanceName, string attachName)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.DetachLWF(attachName);
		});
	}

	public void DetachLWF(string instanceName, LWFObject lwfObject)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.DetachLWF(lwfObject.lwf);
		});
	}

	public void DetachAllLWFs(string instanceName)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.DetachAllLWFs();
		});
	}

	public virtual void Pause()
	{
		resumeCount--;
	}

	public virtual void Resume()
	{
		resumeCount++;
	}

	public virtual void Activate()
	{
		AddLoadCallback(delegate
		{
			activateCount++;
			if (activateCount == 1)
			{
				bool attachVisible = lwf.attachVisible;
				lwf.SetAttachVisible(visible: true);
				lwf.Render();
				lwf.SetAttachVisible(attachVisible);
				base.gameObject.SetActive(value: true);
			}
		});
	}

	public virtual void Deactivate()
	{
		AddLoadCallback(delegate
		{
			activateCount--;
			if (activateCount == 0)
			{
				bool attachVisible = lwf.attachVisible;
				lwf.SetAttachVisible(visible: false);
				lwf.Render();
				lwf.SetAttachVisible(attachVisible);
				base.gameObject.SetActive(value: false);
			}
		});
	}

	public static void SetLoader(Func<string, byte[]> lwfDataLoader = null, Func<string, Texture2D> textureLoader = null, Action<Texture2D> textureUnloader = null)
	{
		LWF.UnityRenderer.ResourceCache resourceCache = LWF.UnityRenderer.ResourceCache.SharedInstance();
		resourceCache.SetLoader(lwfDataLoader, textureLoader, textureUnloader);
	}

	public static void SetBitmapFontLoader(Func<string, byte[]> dataLoader = null, Func<string, Texture2D> textureLoader = null, Action<Texture2D> textureUnloader = null)
	{
		BitmapFont.ResourceCache resourceCache = BitmapFont.ResourceCache.SharedInstance();
		resourceCache.SetLoader(dataLoader, textureLoader, textureUnloader);
	}

	public void AddEventHandler(string eventName, Action<Movie, Button> eventHandler)
	{
		AddLoadCallback(delegate
		{
			lwf.AddEventHandler(eventName, eventHandler);
		});
	}

	public void RemoveEventHandler(string eventName, Action<Movie, Button> eventHandler)
	{
		AddLoadCallback(delegate
		{
			lwf.RemoveEventHandler(eventName, eventHandler);
		});
	}

	public void ClearEventHandler(string eventName)
	{
		AddLoadCallback(delegate
		{
			lwf.ClearEventHandler(eventName);
		});
	}

	public void SetEventHandler(string eventName, Action<Movie, Button> eventHandler)
	{
		AddLoadCallback(delegate
		{
			lwf.SetEventHandler(eventName, eventHandler);
		});
	}

	public void SetProgramObjectConstructor(string programObjectName, Func<ProgramObject, int, int, int, LWF.Renderer> programObjectConstructor)
	{
		AddLoadCallback(delegate
		{
			lwf.SetProgramObjectConstructor(programObjectName, programObjectConstructor);
		});
	}

	public void AddMovieEventHandler(string instanceName, Action<Movie> load = null, Action<Movie> postLoad = null, Action<Movie> unload = null, Action<Movie> enterFrame = null, Action<Movie> update = null, Action<Movie> render = null)
	{
		AddLoadCallback(delegate
		{
			lwf.AddMovieEventHandler(instanceName, load, postLoad, unload, enterFrame, update, render);
		});
	}

	public void RemoveMovieEventHandler(string instanceName, Action<Movie> load = null, Action<Movie> postLoad = null, Action<Movie> unload = null, Action<Movie> enterFrame = null, Action<Movie> update = null, Action<Movie> render = null)
	{
		AddLoadCallback(delegate
		{
			lwf.RemoveMovieEventHandler(instanceName, load, postLoad, unload, enterFrame, update, render);
		});
	}

	public void ClearMovieEventHandler(string instanceName)
	{
		AddLoadCallback(delegate
		{
			lwf.ClearMovieEventHandler(instanceName);
		});
	}

	public void ClearMovieEventHandler(string instanceName, MovieEventHandlers.Type type)
	{
		AddLoadCallback(delegate
		{
			lwf.ClearMovieEventHandler(instanceName, type);
		});
	}

	public void SetMovieEventHandler(string instanceName, Action<Movie> load = null, Action<Movie> postLoad = null, Action<Movie> unload = null, Action<Movie> enterFrame = null, Action<Movie> update = null, Action<Movie> render = null)
	{
		AddLoadCallback(delegate
		{
			lwf.SetMovieEventHandler(instanceName, load, postLoad, unload, enterFrame, update, render);
		});
	}

	public void AddButtonEventHandler(string instanceName, Action<Button> load = null, Action<Button> unload = null, Action<Button> enterFrame = null, Action<Button> update = null, Action<Button> render = null, Action<Button> press = null, Action<Button> release = null, Action<Button> rollOver = null, Action<Button> rollOut = null, Action<Button, int> keyPress = null)
	{
		AddLoadCallback(delegate
		{
			lwf.AddButtonEventHandler(instanceName, load, unload, enterFrame, update, render, press, release, rollOver, rollOut, keyPress);
		});
	}

	public void RemoveButtonEventHandler(string instanceName, Action<Button> load = null, Action<Button> unload = null, Action<Button> enterFrame = null, Action<Button> update = null, Action<Button> render = null, Action<Button> press = null, Action<Button> release = null, Action<Button> rollOver = null, Action<Button> rollOut = null, Action<Button, int> keyPress = null)
	{
		AddLoadCallback(delegate
		{
			lwf.RemoveButtonEventHandler(instanceName, load, unload, enterFrame, update, render, press, release, rollOver, rollOut, keyPress);
		});
	}

	public void ClearButtonEventHandler(string instanceName)
	{
		AddLoadCallback(delegate
		{
			lwf.ClearButtonEventHandler(instanceName);
		});
	}

	public void ClearButtonEventHandler(string instanceName, ButtonEventHandlers.Type type)
	{
		AddLoadCallback(delegate
		{
			lwf.ClearButtonEventHandler(instanceName, type);
		});
	}

	public void SetButtonEventHandler(string instanceName, Action<Button> load = null, Action<Button> unload = null, Action<Button> enterFrame = null, Action<Button> update = null, Action<Button> render = null, Action<Button> press = null, Action<Button> release = null, Action<Button> rollOver = null, Action<Button> rollOut = null, Action<Button, int> keyPress = null)
	{
		AddLoadCallback(delegate
		{
			lwf.SetButtonEventHandler(instanceName, load, unload, enterFrame, update, render, press, release, rollOver, rollOut, keyPress);
		});
	}

	public void Init()
	{
		AddLoadCallback(delegate
		{
			lwf.Init();
		});
	}

	public void SetMovieCommand(string[] instanceNames, Action<Movie> cmd)
	{
		AddLoadCallback(delegate
		{
			lwf.SetMovieCommand(instanceNames, cmd);
		});
	}

	public void ClearProperty()
	{
		AddLoadCallback(delegate
		{
			lwf.property.Clear();
		});
	}

	public void Move(float x, float y)
	{
		AddLoadCallback(delegate
		{
			lwf.property.Move(x, y);
		});
	}

	public void MoveTo(float x, float y)
	{
		AddLoadCallback(delegate
		{
			lwf.property.MoveTo(x, y);
		});
	}

	public void Rotate(float degree)
	{
		AddLoadCallback(delegate
		{
			lwf.property.Rotate(degree);
		});
	}

	public void RotateTo(float degree)
	{
		AddLoadCallback(delegate
		{
			lwf.property.RotateTo(degree);
		});
	}

	public void Scale(float x, float y)
	{
		AddLoadCallback(delegate
		{
			lwf.property.Scale(x, y);
		});
	}

	public void ScaleTo(float x, float y)
	{
		AddLoadCallback(delegate
		{
			lwf.property.ScaleTo(x, y);
		});
	}

	public void SetMatrix(Matrix m)
	{
		AddLoadCallback(delegate
		{
			lwf.property.SetMatrix(m);
		});
	}

	public void SetAlpha(float alpha)
	{
		AddLoadCallback(delegate
		{
			lwf.property.SetAlpha(alpha);
		});
	}

	public void SetColorTransform(ColorTransform c)
	{
		AddLoadCallback(delegate
		{
			lwf.property.SetColorTransform(c);
		});
	}

	public void AddMovieLoadHandler(string instanceName, Action<Movie> handler, bool immortal = false)
	{
		AddLoadCallback(delegate
		{
			Action<Movie> h = null;
			h = delegate(Movie m)
			{
				if (!immortal)
				{
					lwf.RemoveMovieEventHandler(instanceName, h);
				}
				handler(m);
			};
			Movie movie = lwf[instanceName];
			if (movie != null)
			{
				handler(movie);
				if (immortal)
				{
					lwf.AddMovieEventHandler(instanceName, h);
				}
			}
			else
			{
				lwf.AddMovieEventHandler(instanceName, h);
			}
		});
	}

	public void PlayMovie(string instanceName, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.Play();
		}, immortal);
	}

	public void StopMovie(string instanceName, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.Stop();
		}, immortal);
	}

	public void NextFrameMovie(string instanceName, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.NextFrame();
		}, immortal);
	}

	public void PrevFrameMovie(string instanceName, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.PrevFrame();
		}, immortal);
	}

	public void SetVisibleMovie(string instanceName, bool visible, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.SetVisible(visible);
		}, immortal);
	}

	public void GotoAndStopMovie(string instanceName, string label, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.GotoAndStop(label);
		}, immortal);
	}

	public void GotoAndStopMovie(string instanceName, int frameNo, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.GotoAndStop(frameNo);
		}, immortal);
	}

	public void GotoAndPlayMovie(string instanceName, string label, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.GotoAndPlay(label);
		}, immortal);
	}

	public void GotoAndPlayMovie(string instanceName, int frameNo, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.GotoAndPlay(frameNo);
		}, immortal);
	}

	public void MoveMovie(string instanceName, float vx, float vy, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.Move(vx, vy);
		}, immortal);
	}

	public void MoveToMovie(string instanceName, float vx, float vy, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.MoveTo(vx, vy);
		}, immortal);
	}

	public void RotateMovie(string instanceName, float degree, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.Rotate(degree);
		}, immortal);
	}

	public void RotateToMovie(string instanceName, float degree, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.RotateTo(degree);
		}, immortal);
	}

	public void ScaleMovie(string instanceName, float vx, float vy, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.Scale(vx, vy);
		}, immortal);
	}

	public void ScaleToMovie(string instanceName, float vx, float vy, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.ScaleTo(vx, vy);
		}, immortal);
	}

	public void SetMatrixMovie(string instanceName, Matrix matrix, float sx = 1f, float sy = 1f, float r = 0f, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.SetMatrix(matrix, sx, sy, r);
		}, immortal);
	}

	public void SetAlphaMovie(string instanceName, float v, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.SetAlpha(v);
		}, immortal);
	}

	public void SetColorTransformMovie(string instanceName, ColorTransform c, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.SetColorTransform(c);
		}, immortal);
	}

	public void SetRenderingOffsetMovie(string instanceName, int rOffset, bool immortal = false)
	{
		AddMovieLoadHandler(instanceName, delegate(Movie m)
		{
			m.SetRenderingOffset(rOffset);
		}, immortal);
	}
}
