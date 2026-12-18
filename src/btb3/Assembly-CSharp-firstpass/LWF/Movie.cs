using System;
using System.Collections.Generic;
using LWF.Format;

namespace LWF;

public class Movie : IObject
{
	private global::LWF.Format.Movie m_data;

	private IObject m_instanceHead;

	private IObject m_instanceTail;

	private Object[] m_displayList;

	private Dictionary<string, List<Action>> m_eventHandlers;

	private MovieEventHandlers m_handler;

	private Dictionary<string, Movie> m_attachedMovies;

	private SortedDictionary<int, Movie> m_attachedMovieList;

	private SortedDictionary<int, int> m_attachedMovieDescendingList;

	private Dictionary<string, bool> m_detachedMovies;

	private Dictionary<string, LWFContainer> m_attachedLWFs;

	private SortedDictionary<int, LWFContainer> m_attachedLWFList;

	private SortedDictionary<int, int> m_attachedLWFDescendingList;

	private Dictionary<string, bool> m_detachedLWFs;

	private Dictionary<string, bool> m_texts;

	private string m_attachName;

	private int m_totalFrames;

	private int m_currentFrameInternal;

	private int m_currentFrameCurrent;

	private int m_execedFrame;

	private int m_animationPlayedFrame;

	private int m_depth;

	private int m_lastControlOffset;

	private int m_lastControls;

	private int m_lastControlAnimationOffset;

	private int m_movieExecCount;

	private int m_postExecCount;

	private bool m_active;

	private bool m_visible;

	private bool m_playing;

	private bool m_jumped;

	private bool m_overriding;

	private bool m_hasButton;

	private bool m_postLoaded;

	private bool m_lastHasButton;

	private bool m_skipped;

	private bool m_attachMovieExeced;

	private bool m_attachMoviePostExeced;

	private Matrix m_matrix0;

	private Matrix m_matrix1;

	private ColorTransform m_colorTransform0;

	private ColorTransform m_colorTransform1;

	private Property m_property;

	public global::LWF.Format.Movie data => m_data;

	public string attachName
	{
		get
		{
			return m_attachName;
		}
		set
		{
			m_attachName = value;
		}
	}

	public int depth
	{
		get
		{
			return m_depth;
		}
		set
		{
			m_depth = value;
		}
	}

	public int currentFrame => m_currentFrameInternal + 1;

	public int totalFrames => m_totalFrames;

	public bool playing => m_playing;

	public bool visible => m_visible;

	public bool hasButton => m_hasButton;

	public Movie this[string instanceName] => SearchMovieInstance(instanceName);

	public float x
	{
		get
		{
			if (m_property.hasMatrix)
			{
				return m_property.matrix.translateX;
			}
			return Utility.GetX(this);
		}
		set
		{
			if (!m_property.hasMatrix)
			{
				Utility.SyncMatrix(this);
			}
			m_property.MoveTo(value, m_property.matrix.translateY);
		}
	}

	public float y
	{
		get
		{
			if (m_property.hasMatrix)
			{
				return m_property.matrix.translateY;
			}
			return Utility.GetY(this);
		}
		set
		{
			if (!m_property.hasMatrix)
			{
				Utility.SyncMatrix(this);
			}
			m_property.MoveTo(m_property.matrix.translateX, value);
		}
	}

	public float scaleX
	{
		get
		{
			if (m_property.hasMatrix)
			{
				return m_property.m_scaleX;
			}
			return Utility.GetScaleX(this);
		}
		set
		{
			if (!m_property.hasMatrix)
			{
				Utility.SyncMatrix(this);
			}
			m_property.ScaleTo(value, m_property.m_scaleY);
		}
	}

	public float scaleY
	{
		get
		{
			if (m_property.hasMatrix)
			{
				return m_property.m_scaleY;
			}
			return Utility.GetScaleY(this);
		}
		set
		{
			if (!m_property.hasMatrix)
			{
				Utility.SyncMatrix(this);
			}
			m_property.ScaleTo(m_property.m_scaleX, value);
		}
	}

	public float rotation
	{
		get
		{
			if (m_property.hasMatrix)
			{
				return m_property.m_rotation;
			}
			return Utility.GetRotation(this);
		}
		set
		{
			if (!m_property.hasMatrix)
			{
				Utility.SyncMatrix(this);
			}
			m_property.RotateTo(value);
		}
	}

	public float alpha
	{
		get
		{
			if (m_property.hasColorTransform)
			{
				return m_property.colorTransform.multi.alpha;
			}
			return Utility.GetAlpha(this);
		}
		set
		{
			if (!m_property.hasColorTransform)
			{
				Utility.SyncColorTransform(this);
			}
			m_property.SetAlpha(value);
		}
	}

	public float red
	{
		get
		{
			if (m_property.hasColorTransform)
			{
				return m_property.colorTransform.multi.red;
			}
			return Utility.GetRed(this);
		}
		set
		{
			if (!m_property.hasColorTransform)
			{
				Utility.SyncColorTransform(this);
			}
			m_property.SetRed(value);
		}
	}

	public float green
	{
		get
		{
			if (m_property.hasColorTransform)
			{
				return m_property.colorTransform.multi.green;
			}
			return Utility.GetGreen(this);
		}
		set
		{
			if (!m_property.hasColorTransform)
			{
				Utility.SyncColorTransform(this);
			}
			m_property.SetGreen(value);
		}
	}

	public float blue
	{
		get
		{
			if (m_property.hasColorTransform)
			{
				return m_property.colorTransform.multi.blue;
			}
			return Utility.GetBlue(this);
		}
		set
		{
			if (!m_property.hasColorTransform)
			{
				Utility.SyncColorTransform(this);
			}
			m_property.SetBlue(value);
		}
	}

	public Movie(LWF lwf, Movie parent, int objId, int instId, int matrixId = 0, int colorTransformId = 0, bool attached = false, MovieEventHandlers handler = null, string n = null)
		: base(lwf, parent, (!attached) ? global::LWF.Format.Object.Type.MOVIE : global::LWF.Format.Object.Type.ATTACHEDMOVIE, objId, instId)
	{
		m_data = lwf.data.movies[objId];
		m_matrixId = matrixId;
		m_colorTransformId = colorTransformId;
		m_totalFrames = m_data.frames;
		if (!string.IsNullOrEmpty(n))
		{
			m_name = n;
		}
		m_instanceHead = null;
		m_instanceTail = null;
		m_currentFrameInternal = -1;
		m_execedFrame = -1;
		m_animationPlayedFrame = -1;
		m_lastControlOffset = -1;
		m_lastControls = -1;
		m_lastHasButton = false;
		m_lastControlAnimationOffset = -1;
		m_skipped = false;
		m_postLoaded = false;
		m_active = true;
		m_visible = true;
		m_playing = true;
		m_jumped = false;
		m_overriding = false;
		m_attachMovieExeced = false;
		m_attachMoviePostExeced = false;
		m_movieExecCount = -1;
		m_postExecCount = -1;
		m_property = new Property(lwf);
		m_matrix0 = new Matrix();
		m_matrix1 = new Matrix();
		m_colorTransform0 = new ColorTransform();
		m_colorTransform1 = new ColorTransform();
		m_displayList = new Object[m_data.depths];
		PlayAnimation(MovieClipEvent.ClipEvent.LOAD);
		m_eventHandlers = new Dictionary<string, List<Action>>();
		m_handler = new MovieEventHandlers();
		m_handler.Add(lwf.GetMovieEventHandlers(this));
		m_handler.Add(handler);
		if (!m_handler.Empty())
		{
			m_handler.Call(MovieEventHandlers.Type.LOAD, this);
		}
		lwf.ExecMovieCommand();
	}

	public void SetHandlers(MovieEventHandlers handler)
	{
		m_handler.Add(handler);
	}

	public Point GlobalToLocal(Point point)
	{
		Matrix matrix = new Matrix();
		Utility.InvertMatrix(matrix, m_matrix);
		Utility.CalcMatrixToPoint(out var dx, out var dy, point.x, point.y, matrix);
		return new Point(dx, dy);
	}

	public Point LocalToGlobal(Point point)
	{
		Utility.CalcMatrixToPoint(out var dx, out var dy, point.x, point.y, m_matrix);
		return new Point(dx, dy);
	}

	private void ExecObject(int dlDepth, int objId, int matrixId, int colorTransformId, int instId)
	{
		if (objId == -1)
		{
			return;
		}
		Data data = m_lwf.data;
		global::LWF.Format.Object @object = data.objects[objId];
		int num = @object.objectId;
		Object object2 = m_displayList[dlDepth];
		if (object2 != null && (object2.type != (global::LWF.Format.Object.Type)@object.objectType || object2.objectId != num || (object2.IsMovie() && ((IObject)object2).instanceId != instId)))
		{
			if (m_texts != null && object2.IsText())
			{
				EraseText(object2.objectId);
			}
			object2.Destroy();
			object2 = null;
		}
		if (object2 == null)
		{
			switch ((global::LWF.Format.Object.Type)@object.objectType)
			{
			case global::LWF.Format.Object.Type.BUTTON:
				object2 = new Button(m_lwf, this, num, instId, matrixId, colorTransformId);
				break;
			case global::LWF.Format.Object.Type.GRAPHIC:
				object2 = new Graphic(m_lwf, this, num);
				break;
			case global::LWF.Format.Object.Type.MOVIE:
				object2 = new Movie(m_lwf, this, num, instId, matrixId, colorTransformId);
				break;
			case global::LWF.Format.Object.Type.BITMAP:
				object2 = new Bitmap(m_lwf, this, num);
				break;
			case global::LWF.Format.Object.Type.BITMAPEX:
				object2 = new BitmapEx(m_lwf, this, num);
				break;
			case global::LWF.Format.Object.Type.TEXT:
				object2 = new Text(m_lwf, this, num, instId);
				break;
			case global::LWF.Format.Object.Type.PARTICLE:
				object2 = new Particle(m_lwf, this, num);
				break;
			case global::LWF.Format.Object.Type.PROGRAMOBJECT:
				object2 = new ProgramObject(m_lwf, this, num);
				break;
			}
		}
		if (object2.IsMovie() || object2.IsButton())
		{
			IObject object3 = (IObject)object2;
			object3.linkInstance = null;
			if (m_instanceHead == null)
			{
				m_instanceHead = object3;
			}
			else
			{
				m_instanceTail.linkInstance = object3;
			}
			m_instanceTail = object3;
			if (object2.IsButton())
			{
				m_hasButton = true;
			}
		}
		if (m_texts != null && object2.IsText())
		{
			InsertText(object2.objectId);
		}
		m_displayList[dlDepth] = object2;
		object2.execCount = m_movieExecCount;
		object2.Exec(matrixId, colorTransformId);
	}

	public void Override(bool overriding)
	{
		m_overriding = overriding;
	}

	public override void Exec(int matrixId = 0, int colorTransformId = 0)
	{
		m_attachMovieExeced = false;
		m_attachMoviePostExeced = false;
		base.Exec(matrixId, colorTransformId);
	}

	public void PostExec(bool progressing)
	{
		m_hasButton = false;
		if (!m_active)
		{
			return;
		}
		m_execedFrame = -1;
		bool flag = m_postExecCount == m_lwf.execCount;
		if (progressing && m_playing && !m_jumped && !flag)
		{
			m_currentFrameInternal++;
		}
		while (true)
		{
			if (m_currentFrameInternal < 0 || m_currentFrameInternal >= m_totalFrames)
			{
				m_currentFrameInternal = 0;
			}
			if (m_currentFrameInternal == m_execedFrame)
			{
				break;
			}
			m_currentFrameCurrent = m_currentFrameInternal;
			m_execedFrame = m_currentFrameCurrent;
			Data data = m_lwf.data;
			Frame frame = data.frames[m_data.frameOffset + m_currentFrameCurrent];
			int num;
			if (m_lastControlOffset == frame.controlOffset && m_lastControls == frame.controls)
			{
				num = m_lastControlAnimationOffset;
				if (m_skipped)
				{
					for (IObject instanceHead = m_instanceHead; instanceHead != null; instanceHead = instanceHead.linkInstance)
					{
						if (instanceHead.IsMovie())
						{
							Movie movie = (Movie)instanceHead;
							movie.m_attachMovieExeced = false;
							movie.m_attachMoviePostExeced = false;
						}
						else if (instanceHead.IsButton())
						{
							((Button)instanceHead).EnterFrame();
						}
					}
					m_hasButton = m_lastHasButton;
				}
				else
				{
					for (int i = 0; i < m_data.depths; i++)
					{
						Object @object = m_displayList[i];
						if (@object != null)
						{
							if (!flag)
							{
								@object.matrixIdChanged = false;
								@object.colorTransformIdChanged = false;
							}
							if (@object.IsMovie())
							{
								Movie movie2 = (Movie)@object;
								movie2.m_attachMovieExeced = false;
								movie2.m_attachMoviePostExeced = false;
							}
							else if (@object.IsButton())
							{
								((Button)@object).EnterFrame();
								m_hasButton = true;
							}
						}
					}
					m_lastHasButton = m_hasButton;
					m_skipped = true;
				}
			}
			else
			{
				m_movieExecCount++;
				m_instanceHead = null;
				m_instanceTail = null;
				m_lastControlOffset = frame.controlOffset;
				m_lastControls = frame.controls;
				num = -1;
				for (int j = 0; j < frame.controls; j++)
				{
					Control control = data.controls[frame.controlOffset + j];
					switch ((Control.Type)control.controlType)
					{
					case Control.Type.MOVE:
					{
						Place place = data.places[control.controlId];
						ExecObject(place.depth, place.objectId, place.matrixId, 0, place.instanceId);
						break;
					}
					case Control.Type.MOVEM:
					{
						ControlMoveM controlMoveM = data.controlMoveMs[control.controlId];
						Place place4 = data.places[controlMoveM.placeId];
						ExecObject(place4.depth, place4.objectId, controlMoveM.matrixId, 0, place4.instanceId);
						break;
					}
					case Control.Type.MOVEC:
					{
						ControlMoveC controlMoveC = data.controlMoveCs[control.controlId];
						Place place3 = data.places[controlMoveC.placeId];
						ExecObject(place3.depth, place3.objectId, place3.matrixId, controlMoveC.colorTransformId, place3.instanceId);
						break;
					}
					case Control.Type.MOVEMC:
					{
						ControlMoveMC controlMoveMC = data.controlMoveMCs[control.controlId];
						Place place2 = data.places[controlMoveMC.placeId];
						ExecObject(place2.depth, place2.objectId, controlMoveMC.matrixId, controlMoveMC.colorTransformId, place2.instanceId);
						break;
					}
					case Control.Type.ANIMATION:
						if (num == -1)
						{
							num = j;
						}
						break;
					}
				}
				m_lastControlAnimationOffset = num;
				m_lastHasButton = m_hasButton;
				for (int k = 0; k < m_data.depths; k++)
				{
					Object object2 = m_displayList[k];
					if (object2 != null && object2.execCount != m_movieExecCount)
					{
						if (m_texts != null && object2.IsText())
						{
							EraseText(object2.objectId);
						}
						object2.Destroy();
						m_displayList[k] = null;
					}
				}
			}
			m_attachMovieExeced = true;
			if (m_attachedMovies != null)
			{
				foreach (Movie value2 in m_attachedMovieList.Values)
				{
					value2?.Exec();
				}
			}
			m_attachMoviePostExeced = true;
			for (IObject instanceHead = m_instanceHead; instanceHead != null; instanceHead = instanceHead.linkInstance)
			{
				if (instanceHead.IsMovie())
				{
					Movie movie3 = (Movie)instanceHead;
					movie3.PostExec(progressing);
					if (!m_hasButton && movie3.m_hasButton)
					{
						m_hasButton = true;
					}
				}
			}
			if (m_attachedMovies != null)
			{
				foreach (KeyValuePair<string, bool> detachedMovie in m_detachedMovies)
				{
					string key = detachedMovie.Key;
					if (m_attachedMovies.TryGetValue(key, out var value))
					{
						DeleteAttachedMovie(this, value, destroy: true, deleteFromDetachedMovies: false);
					}
				}
				m_detachedMovies.Clear();
				foreach (Movie value3 in m_attachedMovieList.Values)
				{
					if (value3 != null)
					{
						value3.PostExec(progressing);
						if (!m_hasButton && value3.m_hasButton)
						{
							m_hasButton = true;
						}
					}
				}
			}
			if (m_attachedLWFs != null)
			{
				m_hasButton = true;
			}
			if (!m_postLoaded)
			{
				m_postLoaded = true;
				if (!m_handler.Empty())
				{
					m_handler.Call(MovieEventHandlers.Type.POSTLOAD, this);
				}
			}
			if (num != -1 && m_execedFrame == m_currentFrameInternal && (m_animationPlayedFrame != m_currentFrameCurrent || m_jumped))
			{
				for (int l = num; l < frame.controls; l++)
				{
					Control control2 = data.controls[frame.controlOffset + l];
					m_lwf.PlayAnimation(control2.controlId, this);
				}
			}
			m_animationPlayedFrame = m_currentFrameCurrent;
			if (m_currentFrameCurrent == m_currentFrameInternal)
			{
				m_jumped = false;
			}
		}
		PlayAnimation(MovieClipEvent.ClipEvent.ENTERFRAME);
		if (!m_handler.Empty())
		{
			m_handler.Call(MovieEventHandlers.Type.ENTERFRAME, this);
		}
		m_postExecCount = m_lwf.execCount;
	}

	private void UpdateObject(Object obj, Matrix m, ColorTransform c, bool matrixChanged, bool colorTransformChanged)
	{
		Matrix m2 = ((obj.IsMovie() && ((Movie)obj).m_property.hasMatrix) ? m : ((!matrixChanged && obj.updated && !obj.matrixIdChanged) ? null : Utility.CalcMatrix(m_lwf, m_matrix1, m, obj.matrixId)));
		ColorTransform c2 = ((obj.IsMovie() && ((Movie)obj).m_property.hasColorTransform) ? c : ((!colorTransformChanged && obj.updated && !obj.colorTransformIdChanged) ? null : Utility.CalcColorTransform(m_lwf, m_colorTransform1, c, obj.colorTransformId)));
		obj.Update(m2, c2);
	}

	public override void Update(Matrix m, ColorTransform c)
	{
		if (!m_active)
		{
			return;
		}
		bool matrixChanged;
		bool colorTransformChanged;
		if (m_overriding)
		{
			matrixChanged = true;
			colorTransformChanged = true;
		}
		else
		{
			matrixChanged = m_matrix.SetWithComparing(m);
			colorTransformChanged = m_colorTransform.SetWithComparing(c);
		}
		if (!m_handler.Empty())
		{
			m_handler.Call(MovieEventHandlers.Type.UPDATE, this);
		}
		if (m_property.hasMatrix)
		{
			matrixChanged = true;
			m = Utility.CalcMatrix(m_matrix0, m_matrix, m_property.matrix);
		}
		else
		{
			m = m_matrix;
		}
		if (m_property.hasColorTransform)
		{
			colorTransformChanged = true;
			c = Utility.CalcColorTransform(m_colorTransform0, m_colorTransform, m_property.colorTransform);
		}
		else
		{
			c = m_colorTransform;
		}
		for (int i = 0; i < m_data.depths; i++)
		{
			Object @object = m_displayList[i];
			if (@object != null)
			{
				UpdateObject(@object, m, c, matrixChanged, colorTransformChanged);
			}
		}
		if (m_attachedMovies == null && m_attachedLWFs == null)
		{
			return;
		}
		if (m_attachedMovies != null)
		{
			foreach (Movie value2 in m_attachedMovieList.Values)
			{
				if (value2 != null)
				{
					UpdateObject(value2, m, c, matrixChanged, colorTransformChanged);
				}
			}
		}
		if (m_attachedLWFs == null)
		{
			return;
		}
		foreach (KeyValuePair<string, bool> detachedLWF in m_detachedLWFs)
		{
			string key = detachedLWF.Key;
			if (m_attachedLWFs.TryGetValue(key, out var value))
			{
				DeleteAttachedLWF(this, value, destroy: true, deleteFromDetachedLWFs: false);
			}
		}
		m_detachedLWFs.Clear();
		foreach (LWFContainer value3 in m_attachedLWFList.Values)
		{
			m_lwf.RenderObject(value3.child.Exec(m_lwf.thisTick, m, c));
		}
	}

	public override void LinkButton()
	{
		if (!m_visible || !m_active || !m_hasButton)
		{
			return;
		}
		if (m_attachedLWFs != null)
		{
			foreach (LWFContainer value in m_attachedLWFList.Values)
			{
				value?.LinkButton();
			}
		}
		if (m_attachedMovies != null)
		{
			foreach (Movie value2 in m_attachedMovieList.Values)
			{
				if (value2 != null && value2.m_hasButton)
				{
					value2.LinkButton();
				}
			}
		}
		for (int i = 0; i < m_data.depths; i++)
		{
			Object @object = m_displayList[i];
			if (@object == null)
			{
				continue;
			}
			if (@object.IsButton())
			{
				((Button)@object).LinkButton();
			}
			else if (@object.IsMovie())
			{
				Movie movie = (Movie)@object;
				if (movie.m_hasButton)
				{
					movie.LinkButton();
				}
			}
		}
	}

	public override void Render(bool v, int rOffset)
	{
		if (!m_visible || !m_active)
		{
			v = false;
		}
		if (v && !m_handler.Empty())
		{
			m_handler.Call(MovieEventHandlers.Type.RENDER, this);
		}
		if (m_property.hasRenderingOffset)
		{
			m_lwf.RenderOffset();
			rOffset = m_property.renderingOffset;
		}
		if (rOffset == int.MinValue)
		{
			m_lwf.ClearRenderOffset();
		}
		for (int i = 0; i < m_data.depths; i++)
		{
			m_displayList[i]?.Render(v, rOffset);
		}
		if (m_attachedMovies != null)
		{
			foreach (Movie value in m_attachedMovieList.Values)
			{
				value?.Render(v, rOffset);
			}
		}
		if (m_attachedLWFs == null)
		{
			return;
		}
		foreach (LWFContainer value2 in m_attachedLWFList.Values)
		{
			if (value2 != null)
			{
				LWF child = value2.child;
				child.SetAttachVisible(v);
				m_lwf.RenderObject(child.Render(m_lwf.renderingIndex, m_lwf.renderingCount, rOffset));
			}
		}
	}

	public override void Inspect(Action<Object, int, int, int> inspector, int hierarchy, int inspectDepth, int rOffset)
	{
		if (m_property.hasRenderingOffset)
		{
			m_lwf.RenderOffset();
			rOffset = m_property.renderingOffset;
		}
		if (rOffset == int.MinValue)
		{
			m_lwf.ClearRenderOffset();
		}
		inspector(this, hierarchy, inspectDepth, rOffset);
		hierarchy++;
		int i;
		for (i = 0; i < m_data.depths; i++)
		{
			m_displayList[i]?.Inspect(inspector, hierarchy, i, rOffset);
		}
		if (m_attachedMovies != null)
		{
			foreach (Movie value in m_attachedMovieList.Values)
			{
				value?.Inspect(inspector, hierarchy, i++, rOffset);
			}
		}
		if (m_attachedLWFs == null)
		{
			return;
		}
		foreach (LWFContainer value2 in m_attachedLWFList.Values)
		{
			if (value2 != null)
			{
				LWF child = value2.child;
				m_lwf.RenderObject(child.Inspect(inspector, hierarchy, i++, rOffset));
			}
		}
	}

	public override void Destroy()
	{
		for (int i = 0; i < m_data.depths; i++)
		{
			m_displayList[i]?.Destroy();
		}
		if (m_attachedMovies != null)
		{
			foreach (KeyValuePair<string, Movie> attachedMovie in m_attachedMovies)
			{
				attachedMovie.Value.Destroy();
			}
			m_attachedMovies = null;
			m_detachedMovies = null;
			m_attachedMovieList = null;
		}
		if (m_attachedLWFs != null)
		{
			foreach (KeyValuePair<string, LWFContainer> attachedLWF in m_attachedLWFs)
			{
				if (attachedLWF.Value.child.detachHandler != null)
				{
					attachedLWF.Value.child.detachHandler(attachedLWF.Value.child);
				}
			}
			m_attachedLWFs = null;
			m_detachedLWFs = null;
			m_attachedLWFList = null;
		}
		PlayAnimation(MovieClipEvent.ClipEvent.UNLOAD);
		if (!m_handler.Empty())
		{
			m_handler.Call(MovieEventHandlers.Type.UNLOAD, this);
		}
		m_displayList = null;
		m_property = null;
		base.Destroy();
	}

	public void PlayAnimation(MovieClipEvent.ClipEvent clipEvent)
	{
		MovieClipEvent[] movieClipEvents = m_lwf.data.movieClipEvents;
		for (int i = 0; i < m_data.clipEvents; i++)
		{
			MovieClipEvent movieClipEvent = movieClipEvents[m_data.clipEventId + i];
			if (((uint)movieClipEvent.clipEvent & (uint)clipEvent) != 0)
			{
				m_lwf.PlayAnimation(movieClipEvent.animationId, this);
			}
		}
	}

	public int SearchFrame(string label)
	{
		return m_lwf.SearchFrame(this, label);
	}

	public int SearchFrame(int stringId)
	{
		return m_lwf.SearchFrame(this, stringId);
	}

	public Movie SearchMovieInstance(int stringId, bool recursive = true)
	{
		if (stringId == -1)
		{
			return null;
		}
		for (IObject instanceHead = m_instanceHead; instanceHead != null; instanceHead = instanceHead.linkInstance)
		{
			if (instanceHead.IsMovie() && m_lwf.GetInstanceNameStringId(instanceHead.instanceId) == stringId)
			{
				return (Movie)instanceHead;
			}
			if (recursive && instanceHead.IsMovie())
			{
				Movie movie = ((Movie)instanceHead).SearchMovieInstance(stringId, recursive);
				if (movie != null)
				{
					return movie;
				}
			}
		}
		return null;
	}

	public Movie SearchMovieInstance(string instanceName, bool recursive = true)
	{
		return SearchMovieInstance(m_lwf.GetStringId(instanceName), recursive);
	}

	public Movie SearchMovieInstanceByInstanceId(int instId, bool recursive)
	{
		for (IObject instanceHead = m_instanceHead; instanceHead != null; instanceHead = instanceHead.linkInstance)
		{
			if (instanceHead.IsMovie() && instanceHead.instanceId == instId)
			{
				return (Movie)instanceHead;
			}
			if (recursive && instanceHead.IsMovie())
			{
				Movie movie = ((Movie)instanceHead).SearchMovieInstanceByInstanceId(instId, recursive);
				if (movie != null)
				{
					return movie;
				}
			}
		}
		return null;
	}

	public Button SearchButtonInstance(int stringId, bool recursive = true)
	{
		if (stringId == -1)
		{
			return null;
		}
		for (IObject instanceHead = m_instanceHead; instanceHead != null; instanceHead = instanceHead.linkInstance)
		{
			if (instanceHead.IsButton() && m_lwf.GetInstanceNameStringId(instanceHead.instanceId) == stringId)
			{
				return (Button)instanceHead;
			}
			if (recursive && instanceHead.IsMovie())
			{
				Button button = ((Movie)instanceHead).SearchButtonInstance(stringId, recursive);
				if (button != null)
				{
					return button;
				}
			}
		}
		return null;
	}

	public Button SearchButtonInstance(string instanceName, bool recursive = true)
	{
		return SearchButtonInstance(m_lwf.GetStringId(instanceName), recursive);
	}

	public Button SearchButtonInstanceByInstanceId(int instId, bool recursive)
	{
		for (IObject instanceHead = m_instanceHead; instanceHead != null; instanceHead = instanceHead.linkInstance)
		{
			if (instanceHead.IsButton() && instanceHead.instanceId == instId)
			{
				return (Button)instanceHead;
			}
			if (recursive && instanceHead.IsMovie())
			{
				Button button = ((Movie)instanceHead).SearchButtonInstanceByInstanceId(instId, recursive);
				if (button != null)
				{
					return button;
				}
			}
		}
		return null;
	}

	public void InsertText(int objId)
	{
		global::LWF.Format.Text text = base.lwf.data.texts[objId];
		if (text.nameStringId != -1)
		{
			m_texts[base.lwf.data.strings[text.nameStringId]] = true;
		}
	}

	public void EraseText(int objId)
	{
		global::LWF.Format.Text text = base.lwf.data.texts[objId];
		if (text.nameStringId != -1)
		{
			m_texts.Remove(base.lwf.data.strings[text.nameStringId]);
		}
	}

	public bool SearchText(string textName)
	{
		if (m_texts != null)
		{
			m_texts = new Dictionary<string, bool>();
			for (int i = 0; i < data.depths; i++)
			{
				Object @object = m_displayList[i];
				if (@object != null && @object.IsText())
				{
					InsertText(@object.objectId);
				}
			}
		}
		if (m_texts.TryGetValue(textName, out var _))
		{
			return true;
		}
		return false;
	}

	public void AddEventHandler(string eventName, Action eventHandler)
	{
		if (!m_eventHandlers.TryGetValue(eventName, out var value))
		{
			value = new List<Action>();
			m_eventHandlers[eventName] = value;
		}
		value.Add(eventHandler);
	}

	public void RemoveEventHandler(string eventName, Action eventHandler)
	{
		m_eventHandlers[eventName]?.RemoveAll((Action h) => h == eventHandler);
	}

	public void ClearEventHandler(string eventName)
	{
		m_eventHandlers.Remove(eventName);
	}

	public void SetEventHandler(string eventName, Action eventHandler)
	{
		ClearEventHandler(eventName);
		AddEventHandler(eventName, eventHandler);
	}

	public void DispatchEvent(string eventName)
	{
		List<Action> list = new List<Action>(m_eventHandlers[eventName]);
		foreach (Action item in list)
		{
			item();
		}
	}

	private void ReorderAttachedMovieList(bool reorder, int index, Movie movie)
	{
		m_attachedMovieList[index] = movie;
		m_attachedMovieDescendingList[index] = index;
		if (!reorder)
		{
			return;
		}
		SortedDictionary<int, Movie> attachedMovieList = m_attachedMovieList;
		m_attachedMovieList = new SortedDictionary<int, Movie>();
		m_attachedMovieDescendingList = new SortedDictionary<int, int>(new DescendingComparer<int>());
		int num = 0;
		foreach (Movie value in attachedMovieList.Values)
		{
			value.depth = num;
			m_attachedMovieList[num] = value;
			m_attachedMovieDescendingList[num] = num;
			num++;
		}
	}

	private void DeleteAttachedMovie(Movie parent, Movie movie, bool destroy = true, bool deleteFromDetachedMovies = true)
	{
		string key = movie.attachName;
		int key2 = movie.depth;
		parent.m_attachedMovies.Remove(key);
		parent.m_attachedMovieList.Remove(key2);
		parent.m_attachedMovieDescendingList.Remove(key2);
		if (deleteFromDetachedMovies)
		{
			parent.m_detachedMovies.Remove(key);
		}
		if (destroy)
		{
			movie.Destroy();
		}
	}

	public Movie AttachMovieInternal(Movie movie, string attachName, int attachDepth = -1, bool reorder = false)
	{
		if (m_attachedMovies == null)
		{
			m_attachedMovies = new Dictionary<string, Movie>();
			m_detachedMovies = new Dictionary<string, bool>();
			m_attachedMovieList = new SortedDictionary<int, Movie>();
			m_attachedMovieDescendingList = new SortedDictionary<int, int>(new DescendingComparer<int>());
		}
		if (m_attachedMovies.TryGetValue(attachName, out var value))
		{
			DeleteAttachedMovie(this, value);
		}
		if (!reorder && attachDepth >= 0 && m_attachedMovieList.TryGetValue(attachDepth, out value))
		{
			DeleteAttachedMovie(this, value);
		}
		movie.m_attachName = attachName;
		if (attachDepth >= 0)
		{
			movie.depth = attachDepth;
		}
		else
		{
			SortedDictionary<int, int>.KeyCollection.Enumerator enumerator = m_attachedMovieDescendingList.Keys.GetEnumerator();
			if (enumerator.MoveNext())
			{
				movie.depth = enumerator.Current + 1;
			}
			else
			{
				movie.depth = 0;
			}
		}
		m_attachedMovies[attachName] = movie;
		ReorderAttachedMovieList(reorder, movie.depth, movie);
		return movie;
	}

	public Movie AttachMovie(string linkageName, string attachName, int attachDepth = -1, bool reorder = false, Action<Movie> load = null, Action<Movie> postLoad = null, Action<Movie> unload = null, Action<Movie> enterFrame = null, Action<Movie> update = null, Action<Movie> render = null)
	{
		int num = m_lwf.SearchMovieLinkage(m_lwf.GetStringId(linkageName));
		if (num == -1)
		{
			return null;
		}
		MovieEventHandlers movieEventHandlers = new MovieEventHandlers();
		movieEventHandlers.Add(load, postLoad, unload, enterFrame, update, render);
		Movie movie = new Movie(m_lwf, this, num, -1, 0, 0, attached: true, movieEventHandlers, attachName);
		if (m_attachMovieExeced)
		{
			movie.Exec();
		}
		if (m_attachMoviePostExeced)
		{
			movie.PostExec(progressing: true);
		}
		return AttachMovieInternal(movie, attachName, attachDepth, reorder);
	}

	public Movie AttachMovie(Movie movie, string attachName, int attachDepth = -1, bool reorder = false, Action<Movie> load = null, Action<Movie> postLoad = null, Action<Movie> unload = null, Action<Movie> enterFrame = null, Action<Movie> update = null, Action<Movie> render = null)
	{
		DeleteAttachedMovie(movie.parent, movie, destroy: false);
		MovieEventHandlers movieEventHandlers = new MovieEventHandlers();
		movieEventHandlers.Add(load, postLoad, unload, enterFrame, update, render);
		movie.SetHandlers(movieEventHandlers);
		movie.m_name = attachName;
		return AttachMovieInternal(movie, attachName, attachDepth, reorder);
	}

	public void SwapAttachedMovieDepth(int depth0, int depth1)
	{
		if (m_attachedMovies != null)
		{
			m_attachedMovieList.TryGetValue(depth0, out var value);
			m_attachedMovieList.TryGetValue(depth1, out var value2);
			if (value != null)
			{
				value.depth = depth1;
			}
			if (value2 != null)
			{
				value2.depth = depth0;
			}
			m_attachedMovieList[depth0] = value2;
			m_attachedMovieList[depth1] = value;
		}
	}

	public Movie GetAttachedMovie(string attachName)
	{
		if (m_attachedMovies != null && m_attachedMovies.TryGetValue(attachName, out var value))
		{
			return value;
		}
		return null;
	}

	public Movie GetAttachedMovie(int attachDepth)
	{
		if (m_attachedMovies != null && m_attachedMovieList.TryGetValue(attachDepth, out var value))
		{
			return value;
		}
		return null;
	}

	public Movie SearchAttachedMovie(string attachName, bool recursive = true)
	{
		Movie attachedMovie = GetAttachedMovie(attachName);
		if (attachedMovie != null)
		{
			return attachedMovie;
		}
		if (!recursive)
		{
			return null;
		}
		for (IObject instanceHead = m_instanceHead; instanceHead != null; instanceHead = instanceHead.linkInstance)
		{
			if (instanceHead.IsMovie())
			{
				Movie movie = ((Movie)instanceHead).SearchAttachedMovie(attachName, recursive);
				if (movie != null)
				{
					return movie;
				}
			}
		}
		return null;
	}

	public void DetachMovie(string attachName)
	{
		if (m_detachedMovies != null)
		{
			m_detachedMovies[attachName] = true;
		}
	}

	public void DetachMovie(int attachDepth)
	{
		if (m_detachedMovies != null && m_attachedMovieList.TryGetValue(attachDepth, out var value))
		{
			m_detachedMovies[value.attachName] = true;
		}
	}

	public void DetachMovie(Movie movie)
	{
		if (m_detachedMovies != null && movie != null && movie.attachName != null)
		{
			m_detachedMovies[movie.attachName] = true;
		}
	}

	public void DetachFromParent()
	{
		if (m_type == global::LWF.Format.Object.Type.ATTACHEDMOVIE)
		{
			m_active = false;
			if (m_parent != null)
			{
				m_parent.DetachMovie(this);
			}
		}
	}

	private void ReorderAttachedLWFList(bool reorder, int index, LWFContainer lwfContainer)
	{
		m_attachedLWFList[index] = lwfContainer;
		m_attachedLWFDescendingList[index] = index;
		if (!reorder)
		{
			return;
		}
		SortedDictionary<int, LWFContainer> attachedLWFList = m_attachedLWFList;
		m_attachedLWFList = new SortedDictionary<int, LWFContainer>();
		m_attachedLWFDescendingList = new SortedDictionary<int, int>(new DescendingComparer<int>());
		int num = 0;
		foreach (LWFContainer value in attachedLWFList.Values)
		{
			value.child.depth = num;
			m_attachedLWFList[num] = value;
			m_attachedLWFDescendingList[num] = num;
			num++;
		}
	}

	private void DeleteAttachedLWF(Movie parent, LWFContainer lwfContainer, bool destroy = true, bool deleteFromDetachedLWFs = true)
	{
		string key = lwfContainer.child.attachName;
		int key2 = lwfContainer.child.depth;
		parent.m_attachedLWFs.Remove(key);
		parent.m_attachedLWFList.Remove(key2);
		parent.m_attachedLWFDescendingList.Remove(key2);
		if (deleteFromDetachedLWFs)
		{
			parent.m_detachedLWFs.Remove(key);
		}
		if (destroy && lwfContainer.child.detachHandler != null)
		{
			lwfContainer.child.detachHandler(lwfContainer.child);
			lwfContainer.child.parent = null;
			lwfContainer.child.detachHandler = null;
			lwfContainer.child.attachName = null;
			lwfContainer.child.depth = -1;
			lwfContainer.Destroy();
		}
	}

	public void AttachLWF(LWF attachLWF, string attachName, int attachDepth = -1, bool reorder = false, Action<LWF> detachHandler = null)
	{
		if (m_attachedLWFs == null)
		{
			m_attachedLWFs = new Dictionary<string, LWFContainer>();
			m_detachedLWFs = new Dictionary<string, bool>();
			m_attachedLWFList = new SortedDictionary<int, LWFContainer>();
			m_attachedLWFDescendingList = new SortedDictionary<int, int>(new DescendingComparer<int>());
		}
		LWFContainer value;
		if (attachLWF.parent != null)
		{
			attachLWF.parent.m_attachedLWFs.TryGetValue(attachLWF.attachName, out value);
			DeleteAttachedLWF(attachLWF.parent, value, destroy: false);
		}
		if (m_attachedLWFs.TryGetValue(attachName, out value))
		{
			DeleteAttachedLWF(this, value);
		}
		if (!reorder && attachDepth >= 0 && m_attachedLWFList.TryGetValue(attachDepth, out value))
		{
			DeleteAttachedLWF(this, value);
		}
		value = new LWFContainer(this, attachLWF);
		if (attachLWF.interactive)
		{
			m_lwf.interactive = true;
		}
		attachLWF.parent = this;
		attachLWF.detachHandler = detachHandler;
		attachLWF.attachName = attachName;
		if (attachDepth >= 0)
		{
			attachLWF.depth = attachDepth;
		}
		else
		{
			SortedDictionary<int, int>.KeyCollection.Enumerator enumerator = m_attachedLWFDescendingList.Keys.GetEnumerator();
			if (enumerator.MoveNext())
			{
				attachLWF.depth = enumerator.Current + 1;
			}
			else
			{
				attachLWF.depth = 0;
			}
		}
		m_attachedLWFs[attachName] = value;
		ReorderAttachedLWFList(reorder, attachLWF.depth, value);
		m_lwf.isLWFAttached = true;
	}

	public void SwapAttachedLWFDepth(int depth0, int depth1)
	{
		if (m_attachedLWFs != null)
		{
			m_attachedLWFList.TryGetValue(depth0, out var value);
			m_attachedLWFList.TryGetValue(depth1, out var value2);
			if (value != null)
			{
				value.child.depth = depth1;
			}
			if (value2 != null)
			{
				value2.child.depth = depth0;
			}
			m_attachedLWFList[depth0] = value2;
			m_attachedLWFList[depth1] = value;
		}
	}

	public LWF GetAttachedLWF(string attachName)
	{
		if (m_attachedLWFs != null && m_attachedLWFs.TryGetValue(attachName, out var value))
		{
			return value.child;
		}
		return null;
	}

	public LWF GetAttachedLWF(int attachDepth)
	{
		if (m_attachedLWFs != null && m_attachedLWFList.TryGetValue(attachDepth, out var value))
		{
			return value.child;
		}
		return null;
	}

	public LWF SearchAttachedLWF(string attachName, bool recursive = true)
	{
		LWF attachedLWF = GetAttachedLWF(attachName);
		if (attachedLWF != null)
		{
			return attachedLWF;
		}
		if (!recursive)
		{
			return null;
		}
		for (IObject instanceHead = m_instanceHead; instanceHead != null; instanceHead = instanceHead.linkInstance)
		{
			if (instanceHead.IsMovie())
			{
				LWF lWF = ((Movie)instanceHead).SearchAttachedLWF(attachName, recursive);
				if (lWF != null)
				{
					return lWF;
				}
			}
		}
		return null;
	}

	public void DetachLWF(string attachName)
	{
		if (m_detachedLWFs != null)
		{
			m_detachedLWFs[attachName] = true;
		}
	}

	public void DetachLWF(int attachDepth)
	{
		if (m_detachedLWFs != null && m_attachedLWFList.TryGetValue(attachDepth, out var value))
		{
			m_detachedLWFs[value.child.attachName] = true;
		}
	}

	public void DetachLWF(LWF detachLWF)
	{
		if (m_detachedLWFs != null && detachLWF != null && detachLWF.attachName != null)
		{
			m_detachedLWFs[detachLWF.attachName] = true;
		}
	}

	public void DetachAllLWFs()
	{
		if (m_detachedLWFs == null)
		{
			return;
		}
		foreach (LWFContainer value in m_attachedLWFs.Values)
		{
			m_detachedLWFs[value.child.attachName] = true;
		}
	}

	public Movie Play()
	{
		m_playing = true;
		return this;
	}

	public Movie Stop()
	{
		m_playing = false;
		return this;
	}

	public Movie NextFrame()
	{
		m_jumped = true;
		Stop();
		m_currentFrameInternal++;
		return this;
	}

	public Movie PrevFrame()
	{
		m_jumped = true;
		Stop();
		m_currentFrameInternal--;
		return this;
	}

	public Movie GotoFrame(int frameNo)
	{
		GotoFrameInternal(frameNo - 1);
		return this;
	}

	public Movie GotoFrameInternal(int frameNo)
	{
		m_jumped = true;
		Stop();
		m_currentFrameInternal = frameNo;
		return this;
	}

	public Movie SetVisible(bool visible)
	{
		m_visible = visible;
		m_lwf.SetPropertyDirty();
		return this;
	}

	public Movie GotoLabel(string label)
	{
		GotoLabel(m_lwf.GetStringId(label));
		return this;
	}

	public Movie GotoLabel(int stringId)
	{
		GotoFrame(m_lwf.SearchFrame(this, stringId));
		return this;
	}

	public Movie GotoAndStop(string label)
	{
		GotoFrame(m_lwf.SearchFrame(this, m_lwf.GetStringId(label)));
		Stop();
		return this;
	}

	public Movie GotoAndStop(int frameNo)
	{
		GotoFrame(frameNo);
		Stop();
		return this;
	}

	public Movie GotoAndPlay(string label)
	{
		GotoFrame(m_lwf.SearchFrame(this, m_lwf.GetStringId(label)));
		Play();
		return this;
	}

	public Movie GotoAndPlay(int frameNo)
	{
		GotoFrame(frameNo);
		Play();
		return this;
	}

	public Movie Move(float vx, float vy)
	{
		if (!m_property.hasMatrix)
		{
			Utility.SyncMatrix(this);
		}
		m_property.Move(vx, vy);
		return this;
	}

	public Movie MoveTo(float vx, float vy)
	{
		if (!m_property.hasMatrix)
		{
			Utility.SyncMatrix(this);
		}
		m_property.MoveTo(vx, vy);
		return this;
	}

	public Movie Rotate(float degree)
	{
		if (!m_property.hasMatrix)
		{
			Utility.SyncMatrix(this);
		}
		m_property.Rotate(degree);
		return this;
	}

	public Movie RotateTo(float degree)
	{
		if (!m_property.hasMatrix)
		{
			Utility.SyncMatrix(this);
		}
		m_property.RotateTo(degree);
		return this;
	}

	public Movie Scale(float vx, float vy)
	{
		if (!m_property.hasMatrix)
		{
			Utility.SyncMatrix(this);
		}
		m_property.Scale(vx, vy);
		return this;
	}

	public Movie ScaleTo(float vx, float vy)
	{
		if (!m_property.hasMatrix)
		{
			Utility.SyncMatrix(this);
		}
		m_property.ScaleTo(vx, vy);
		return this;
	}

	public Movie SetMatrix(Matrix m, float sx = 1f, float sy = 1f, float r = 0f)
	{
		m_property.SetMatrix(m, sx, sy, r);
		return this;
	}

	public Movie SetAlpha(float v)
	{
		if (!m_property.hasColorTransform)
		{
			Utility.SyncColorTransform(this);
		}
		m_property.SetAlpha(v);
		return this;
	}

	public Movie SetColorTransform(ColorTransform c)
	{
		m_property.SetColorTransform(c);
		return this;
	}

	public Movie SetRenderingOffset(int rOffset)
	{
		m_property.SetRenderingOffset(rOffset);
		return this;
	}
}
