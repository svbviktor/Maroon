using System;
using System.Collections;
using System.Collections.Generic;
using GEAR.Localization;
using Maroon.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;



namespace Maroon.Physics.Viscosimeter
{
    [RequireComponent(typeof(EventTrigger))]
    public class StopWatchStartButton : MonoBehaviour
    {
        private float hover_timer = 0.0f;
        private bool hovering = false;
        [SerializeField] private TMP_Text timer_countdown;
        private TMP_Text text;

        private void Start()
        {
            text = gameObject.GetComponentInChildren<TMP_Text>();
        }

        private void Update()
        {
            if (SimulationController.Instance.enabled)
            {
                if (hover_timer >= 3.0f)
                {
                    //drop the ball after 3 seconds of hovering
                    hovering = false;
                    hover_timer = 0.0f;
                    SimulationController.Instance.StartSimulation();
                    timer_countdown.gameObject.SetActive(false);
                }

                if (hovering)
                {
                    hover_timer += Time.unscaledDeltaTime;
                    int remaining = (int)(3 - Math.Floor(hover_timer));
                    var lm = LanguageManager.Instance;
                    text.text = lm != null
                        ? string.Format(lm.GetString("dropping_in_seconds"), remaining)
                        : "Dropping in " + remaining + " Seconds";
                    timer_countdown.text = remaining.ToString("0");
                }
                else
                {
                    var lm = LanguageManager.Instance;
                    text.text = lm != null ? lm.GetString("btn_start") : "Start";
                    timer_countdown.text = "3";
                }
            }
        }

        public void MouseEnter()
        {
            hovering = true;
            timer_countdown.gameObject.SetActive(true);
        }

        public void MouseExit()
        {
            hover_timer = 0f;
            hovering = false;
            timer_countdown.gameObject.SetActive(false);
        }
    }
}
