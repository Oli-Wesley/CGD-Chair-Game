using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public class PlayerColourHelper : MonoBehaviour
{
   // colour and opacity values
   private Color beanColor;
   private Color seatColor;
   private Color backColor;
   private float opacity = 1;
   
   [Header("the colour customizer components on other player Objects")]
   [SerializeField] private ChairColorCustomiser _chairColor;
   [SerializeField] private BeanColor _beanColor;
   [SerializeField] private List<Renderer> _ignoredRenderers = new List<Renderer>();

   private List<Renderer> _playerRenderers = new List<Renderer>();
   private List<Material> _materialBuffer = new List<Material>();
   private static readonly int MainColorProperty = Shader.PropertyToID("_MainColor");
   private MaterialPropertyBlock _mpb;
   private bool _isTransparent;

   
   // Setters and getters
   public Color BeanColor
   {
      get => beanColor;
      set
      {
         beanColor = value;
         UpdateColors();
         #if  UNITY_EDITOR 
            EditorApplication.RepaintHierarchyWindow();
         #endif
      }
   }

   public Color SeatColor
   {
      get => seatColor;
      set
      {
         seatColor = value;
         UpdateColors();
      }
   }

   public Color BackColor
   {
      get => backColor;
      set
      {
         backColor = value;
         UpdateColors();
      }
   }

   public float Opacity
   {
      get => opacity;
      set
      {
         opacity = value;
         if (opacity > 1)
            opacity = 1;
         if (opacity < 0)
            opacity = 0;
         UpdateOpacity();
      }
   }
   
   
   // gets all renderers and makes sure the colors are correct at the initial state.
   private void Start()
   {
      foreach (var rend in GetComponentsInChildren<Renderer>(true))
      {
         // dont pulse worldUI
         if (rend.transform.tag == "WorldUI")
            continue;
         // skip explicitly ignored renderers
         if (_ignoredRenderers.Contains(rend))
            continue;
         _playerRenderers.Add(rend); 
      }
      UpdateColors();
      UpdateOpacity();
   }
   
   // pulsing
   private Coroutine _pulseRoutine;

   // starts pulsing the opacity between pulseMin and pulseMax.
   // pulseSpeed = how fast it pulses, higher is faster.
   public void StartPulsing(float pulseSpeed, float pulseMin, float pulseMax)
   {
      // stop any existing plsing
      if (_pulseRoutine != null)
         StopCoroutine(_pulseRoutine);

      _pulseRoutine = StartCoroutine(Pulse(pulseSpeed, pulseMin, pulseMax));
   }

   // stops pulsing and sets the player back to fully visible.
   public void StopPulsing()
   {
      if (_pulseRoutine != null)
      {
         StopCoroutine(_pulseRoutine);
         _pulseRoutine = null;
      }
      Opacity = 1;
   }

   private IEnumerator Pulse(float pulseSpeed, float pulseMin, float pulseMax)
   {
      float time = 0;

      while (true)
      {
         time += Time.deltaTime * pulseSpeed;
         
         var wave = (Mathf.Sin(time) + 1) / 2;

         Opacity = Mathf.Lerp(pulseMin, pulseMax, wave);

         yield return null;
      }
   }
   
   
   // updates the colors of the player
   private void UpdateColors()
   {
      _chairColor.SetMainColors(backColor, seatColor);
      _beanColor.SetMainColors(beanColor);
      UpdateOpacity();
   }

   // used when the opacity value is set, changes the opacity on all the materials on the player.
   private void UpdateOpacity()
   {
      _mpb ??= new MaterialPropertyBlock();

      // set opacity on all materials connected to the player.
      foreach (var rend in _playerRenderers)
      {
         if (rend == null || _ignoredRenderers.Contains(rend))
            continue;
         rend.GetMaterials(_materialBuffer);
         foreach (var material in _materialBuffer)
         {
            if (opacity < 0.9999)
            {
               material.SetFloat("_BlendSrc", (float)BlendMode.SrcAlpha);
               material.SetFloat("_BlendDst", (float)BlendMode.OneMinusSrcAlpha);
               material.SetFloat("_ZWrite", 0);
               material.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
               material.SetFloat("_BlendSrc", (float)BlendMode.One);
               material.SetFloat("_BlendDst", (float)BlendMode.Zero);
               material.SetFloat("_ZWrite", 1);
               material.renderQueue = (int)RenderQueue.Geometry;
            }

            var color = material.GetColor(MainColorProperty);
            color.a = opacity;
            material.SetColor(MainColorProperty, color);
         }

         // if this renderer's colour comes from a property block 
         rend.GetPropertyBlock(_mpb);
         if (_mpb.HasColor(MainColorProperty))
         {
            var blockColor = _mpb.GetColor(MainColorProperty);
            blockColor.a = opacity;
            _mpb.SetColor(MainColorProperty, blockColor);
            rend.SetPropertyBlock(_mpb);
         }
      }
   }
   
   
   
   // Colors this object's row in the Hierarchy window, runs when EditorApplication.RepaintHierarchyWindow(); happens
   // only happens if in editor
#if UNITY_EDITOR
   [InitializeOnLoadMethod]
   private static void HookHierarchy()
   {
      EditorApplication.hierarchyWindowItemOnGUI += (id, rect) =>
      {
         var gameObject = EditorUtility.EntityIdToObject(id) as GameObject;
         if (gameObject == null || !gameObject.TryGetComponent(out PlayerColourHelper playerManager)) return;

         EditorGUI.DrawRect(rect, playerManager.beanColor);
         EditorGUI.LabelField(rect, gameObject.name, new GUIStyle(EditorStyles.label)
         {
            normal = { textColor = Color.black },
            fontStyle = FontStyle.Bold
         });
      };
   }
#endif
}
