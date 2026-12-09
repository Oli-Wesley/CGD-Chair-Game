using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerColourHelper : MonoBehaviour
{
   private Color beanColor;
   private Color seatColor;
   private Color backColor;
   private float opacity = 1;
   private List<Material> _playerMaterials = new List<Material>();

   [SerializeField] private ChairColorCustomiser _chairColor;
   [SerializeField] private BeanColor _beanColor;

   public Color BeanColor
   {
      get => beanColor;
      set
      {
         beanColor = value;
         UpdateColours();
      }
   }

   public Color SeatColor
   {
      get => seatColor;
      set
      {
         seatColor = value;
         UpdateColours();
      }
   }

   public Color BackColor
   {
      get => backColor;
      set
      {
         backColor = value;
         UpdateColours();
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
   
   private void Start()
   {
      foreach (var rend in GetComponentsInChildren<Renderer>(true))
      {
         _playerMaterials.AddRange(rend.materials);
      }
   }
   
   private void UpdateColours()
   {
      _chairColor.SetMainColors(backColor, seatColor);
      _beanColor.SetMainColors(beanColor);
   }

   private void UpdateOpacity()
   {
      // set opacity on all materials connected to the player.
      foreach (var material in _playerMaterials)
      {
      }
   }
}
