// CalibrationChart â€” the calibration curve of the experiment (A540 vs protein concentration).
// Built on the standard Maroon chart stack: XCharts.LineChart + Maroon.UI.Charts.LocalizedXChart
// (localized title and axis names, re-rendered when the language changes).
//
// Series 0: measured standards (blank + 1:10 .. 5:10)
// Series 1: trend line A540 = k*x + b
// Series 2: the unknown sample (its own point on the curve)
using System.Collections.Generic;
using Maroon.UI.Charts;
using UnityEngine;
using XCharts;

namespace DAAD.MilkProtein
{
    public class CalibrationChart : LocalizedXChart
    {
        public const int SerieStandards = 0;
        public const int SerieTrend = 1;
        public const int SerieSample = 2;
        public const int SerieProjection = 3;

        [Header("Axes")]
        [SerializeField] private float xMax = 0.6f;    // g/100 ml
        [SerializeField] private float yMax = 0.35f;   // A540
        [SerializeField] private float iconSize = 9f;   // size of the measured points

        [Header("Wiring")]
        [SerializeField] private MilkProteinController controller;

        /// <summary>Raised when a point was added (x, y, isSample).</summary>
        public event System.Action<float, float, bool> OnPointAdded;

        private bool _initialized;
        private bool _subscribed;

        protected override void Awake()
        {
            base.Awake();     // LocalizedXChart: finds the XCharts.LineChart
            EnsureInitialized();
        }

        /// <summary>Set the chart up (also works in edit mode, where Awake is not called).</summary>
        private void EnsureInitialized()
        {
            if (Chart == null) base.Awake();
            if (Chart == null) return;

            if (!_initialized)
            {
                _initialized = true;
                ConfigureChart();
            }

            if (!_subscribed)
            {
                if (controller == null) controller = FindObjectOfType<MilkProteinController>();
                if (controller != null)
                {
                    _subscribed = true;
                    controller.OnPointMeasured += HandlePointMeasured;
                    controller.OnCalibrationUpdated += HandleCalibrationUpdated;
                }
            }
        }

        private void OnDestroy()
        {
            if (controller == null || !_subscribed) return;
            controller.OnPointMeasured -= HandlePointMeasured;
            controller.OnCalibrationUpdated -= HandleCalibrationUpdated;
            _subscribed = false;
        }

        private void ConfigureChart()
        {
            if (Chart == null) return;

            Chart.xAxis0.type = Axis.AxisType.Value;
            Chart.xAxis0.minMaxType = Axis.AxisMinMaxType.Custom;
            Chart.xAxis0.min = 0f;
            Chart.xAxis0.max = xMax;
            Chart.xAxis0.axisName.show = true;
            Chart.xAxis0.axisName.name = "mp_axis_concentration";

            Chart.yAxis0.type = Axis.AxisType.Value;
            Chart.yAxis0.minMaxType = Axis.AxisMinMaxType.Custom;
            Chart.yAxis0.min = 0f;
            Chart.yAxis0.max = yMax;
            Chart.yAxis0.axisName.show = true;
            Chart.yAxis0.axisName.name = "mp_axis_absorbance";

            Chart.title.text = "mp_chart_title";

            // the shipped prefab has the tooltip switched off - the values should be readable
            if (Chart.tooltip != null) Chart.tooltip.show = true;

            EnsureSerie(SerieStandards, SerieType.Scatter, "Standards");
            EnsureSerie(SerieTrend, SerieType.Line, "Trend");
            EnsureSerie(SerieSample, SerieType.Scatter, "Sample");
            EnsureSerie(SerieProjection, SerieType.Line, "Projection");

            Chart.RefreshChart();
        }

        private void EnsureSerie(int index, SerieType type, string name)
        {
            var serie = Chart.series.GetSerie(index);
            if (serie == null)
            {
                Chart.series.AddSerie(type, name);
                serie = Chart.series.GetSerie(index);
            }
            if (serie == null) return;
            serie.type = type;
            serie.name = name;
            serie.show = true;

            // the measured points are drawn as symbols - the shipped prefab has them switched off
            serie.symbol.show = type != SerieType.Line;
            serie.symbol.type = SerieSymbolType.Circle;
            serie.symbol.sizeType = SerieSymbolSizeType.Custom;
            serie.symbol.size = type == SerieType.Line ? 0f : iconSize;
            serie.symbol.selectedSize = type == SerieType.Line ? 0f : iconSize + 2f;
        }

        // ---- data ---------------------------------------------------------------------

        /// <summary>Add a measured standard point to the chart.</summary>
        public void AddStandardPoint(float concentration, float absorbance)
        {
            AddPoint(SerieStandards, concentration, absorbance);
        }

        /// <summary>Add the unknown sample point.</summary>
        public void AddSamplePoint(float concentration, float absorbance)
        {
            AddPoint(SerieSample, concentration, absorbance);
        }

        private void AddPoint(int serieIndex, float x, float y)
        {
            EnsureInitialized();
            if (Chart == null) return;
            Chart.AddData(serieIndex, x, y);

            // the data icons have to be switched on AFTER the point was added:
            // SetDataIconActive only touches the points that already exist
            var serie = Chart.series.GetSerie(serieIndex);
            if (serie != null)
            {
                serie.SetDataIconActive(true);
                serie.SetDataIconSize(iconSize, iconSize);
            }

            Chart.RefreshChart();
            if (OnPointAdded != null) OnPointAdded(x, y, serieIndex == SerieSample);
        }

        /// <summary>Draw the trend line through the measured standards.</summary>
        public void DrawTrend(float slope, float intercept)
        {
            EnsureInitialized();
            if (Chart == null) return;
            var serie = Chart.series.GetSerie(SerieTrend);
            if (serie == null) { EnsureSerie(SerieTrend, SerieType.Line, "Trend"); serie = Chart.series.GetSerie(SerieTrend); }
            if (serie == null) return;

            serie.ClearData();
            serie.AddXYData(0f, intercept);
            serie.AddXYData(xMax, slope * xMax + intercept);
            Chart.RefreshChart();
        }

        /// <summary>Show the projection of the unknown sample onto the X axis (the reading step).</summary>
        public void ShowProjection(float x, float y)
        {
            EnsureInitialized();
            if (Chart == null) return;
            var serie = Chart.series.GetSerie(SerieProjection);
            if (serie == null) { EnsureSerie(SerieProjection, SerieType.Line, "Projection"); serie = Chart.series.GetSerie(SerieProjection); }
            if (serie == null) return;

            serie.ClearData();
            serie.AddXYData(x, 0f);
            serie.AddXYData(x, y);
            Chart.RefreshChart();
        }

        /// <summary>Remove the projection line.</summary>
        public void ClearProjection()
        {
            if (Chart == null) return;
            var serie = Chart.series.GetSerie(SerieProjection);
            if (serie == null) return;
            serie.ClearData();
            Chart.RefreshChart();
        }

        /// <summary>Remove every point and the trend line.</summary>
        public void ClearAll()
        {
            EnsureInitialized();
            if (Chart == null) return;
            for (int i = 0; i < Chart.series.Count; i++)
                Chart.series.GetSerie(i).ClearData();
            Chart.RefreshChart();
        }

        // ---- controller events ---------------------------------------------------------

        private void HandlePointMeasured(CalibrationPoint point)
        {
            if (point == null) return;
            if (point.isSample)
                AddSamplePoint(controller != null ? controller.dilutedConcentration : 0f, point.absorbance);
            else
                AddStandardPoint(point.concentration, point.absorbance);
        }

        private void HandleCalibrationUpdated()
        {
            // the trend line is NOT drawn automatically - the student has to build it
            // (MilkExperimentFlow.BuildTrend), so the button really means something
        }

        /// <summary>Concentration range of the chart axis (g/100 ml).</summary>
        public float XMax { get { return xMax; } }

        /// <summary>Number of the measured standards on the chart.</summary>
        public int StandardPointCount { get { return PointCount(SerieStandards); } }
        /// <summary>Number of the points of the trend line (0 - the line is not built yet).</summary>
        public int TrendPointCount { get { return PointCount(SerieTrend); } }
        /// <summary>Number of the points of the unknown sample (0 - not measured yet).</summary>
        public int SamplePointCount { get { return PointCount(SerieSample); } }
        /// <summary>Number of the points of the projection (0 - the reading step is not shown).</summary>
        public int ProjectionPointCount { get { return PointCount(SerieProjection); } }

        private int PointCount(int serieIndex)
        {
            if (Chart == null) return 0;
            var serie = Chart.series.GetSerie(serieIndex);
            return serie != null ? serie.data.Count : 0;
        }
    }
}
