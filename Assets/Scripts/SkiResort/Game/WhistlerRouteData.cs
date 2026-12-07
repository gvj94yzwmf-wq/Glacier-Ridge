using AlpineResort.Sim;
using UnityEngine;

namespace AlpineResort.Game
{
    /// <summary>
    /// Real Whistler Blackcomb geometry, not an invented massif.
    /// Geographic bounds: 50.04..50.15 N, 123.04..122.86 W (WGS84).
    /// Whistler Mountain 50.05917 N, 122.95694 W, 2,181 m; Blackcomb Peak
    /// 50.08139 N, 122.87083 W, 2,436 m; Whistler Village 675 m.
    /// Lift/run lines were converted from OpenStreetMap ski and aerialway ways
    /// (ODbL, OpenStreetMap contributors). Terrain elevations come from the
    /// public Terrarium elevation tiles at zoom 13, cropped to those bounds.
    /// </summary>
    internal static class WhistlerRouteData
    {
        // OSM way ids are kept beside each route so the source can be audited or refreshed.
        internal static readonly LiftRoute[] Lifts =
        {
            // OSM 29166965/1525851044 | Whistler Village Gondola
            new LiftRoute("Whistler Village Gondola", LiftKind.Gondola, -35.2f, 226.0f, 22.9f, -321.7f),
            // OSM 47941929 | Fitzsimmons Express
            new LiftRoute("Fitzsimmons Express", LiftKind.HighSpeedQuad, -25.8f, 227.1f, -25.4f, 29.5f),
            // OSM 47941921 | Garbanzo Express
            new LiftRoute("Garbanzo Express", LiftKind.HighSpeedQuad, -17.6f, 30.3f, -8.4f, -203.8f),
            // OSM 29166968 | Emerald 6 Express
            new LiftRoute("Emerald 6 Express", LiftKind.HighSpeedQuad, 65.1f, -137.7f, 35.8f, -338.4f),
            // OSM 32775404 | Big Red Express
            new LiftRoute("Big Red Express", LiftKind.HighSpeedQuad, -107.9f, -118.7f, 21.5f, -358.0f),
            // OSM 32775428 | Harmony 6 Express
            new LiftRoute("Harmony 6 Express", LiftKind.HighSpeedQuad, 143.6f, -353.0f, 24.4f, -491.0f),
            // OSM 32828959 | Symphony Express
            new LiftRoute("Symphony Express", LiftKind.HighSpeedQuad, 247.2f, -464.2f, 81.0f, -621.9f),
            // OSM 32775430 | Peak Express
            new LiftRoute("Peak Express", LiftKind.HighSpeedQuad, -15.5f, -357.8f, -57.9f, -455.1f),
            // OSM 32775403 | Creekside Gondola
            new LiftRoute("Creekside Gondola", LiftKind.Gondola, -301.5f, -16.9f, -111.7f, -118.0f),
            // OSM 29362437/1525849949 | Blackcomb Gondola
            new LiftRoute("Blackcomb Gondola", LiftKind.Gondola, 19.5f, 259.8f, 376.0f, 13.5f),
            // OSM 29512562/1525850290 | Excalibur Gondola
            new LiftRoute("Excalibur Gondola", LiftKind.Gondola, -25.2f, 233.6f, 204.6f, 206.2f),
            // OSM 29473072 | Jersey Cream Express
            new LiftRoute("Jersey Cream Express", LiftKind.HighSpeedQuad, 382.5f, 144.3f, 405.9f, -7.9f),
            // OSM 244981854 | Crystal Ridge Express
            new LiftRoute("Crystal Ridge Express", LiftKind.HighSpeedQuad, 339.0f, 305.3f, 453.0f, 160.7f),
            // OSM 29512190 | Glacier Express
            new LiftRoute("Glacier Express", LiftKind.HighSpeedQuad, 390.8f, 145.0f, 534.8f, 10.5f),
            // OSM 29473069 | 7th Heaven Express
            new LiftRoute("7th Heaven Express", LiftKind.HighSpeedQuad, 422.5f, -209.5f, 513.1f, -42.1f),
            // OSM 29473070 | Catskinner Express
            new LiftRoute("Catskinner Express", LiftKind.HighSpeedQuad, 257.2f, 41.8f, 373.8f, 3.5f),
        };

        private static readonly Vector2[] TrailPoints0 =
        {
            new Vector2(-3.6f, -496.5f),
            new Vector2(7.3f, -509.5f),
            new Vector2(14.2f, -526.1f),
            new Vector2(21.7f, -538.4f),
            new Vector2(47.5f, -561.2f),
            new Vector2(57.7f, -566.8f),
            new Vector2(65.9f, -579.7f),
            new Vector2(75.1f, -587.9f),
            new Vector2(85.7f, -589.2f),
            new Vector2(94.2f, -587.3f),
            new Vector2(106.1f, -577.3f),
            new Vector2(126.3f, -566.7f),
            new Vector2(136.2f, -556.7f),
            new Vector2(154.0f, -555.7f),
            new Vector2(159.2f, -553.7f),
            new Vector2(162.2f, -550.6f),
            new Vector2(162.6f, -546.5f),
            new Vector2(152.3f, -534.6f),
            new Vector2(151.3f, -518.4f),
            new Vector2(163.1f, -498.3f),
            new Vector2(167.8f, -485.0f),
            new Vector2(189.2f, -448.2f),
            new Vector2(196.8f, -425.6f),
            new Vector2(196.2f, -414.7f),
            new Vector2(187.4f, -391.4f),
            new Vector2(180.1f, -380.9f),
            new Vector2(172.5f, -380.2f)
        };
        private static readonly Vector2[] TrailPoints1 =
        {
            new Vector2(-8.3f, -205.5f),
            new Vector2(-16.8f, -204.8f),
            new Vector2(-32.8f, -188.0f),
            new Vector2(-50.8f, -163.4f),
            new Vector2(-56.6f, -152.6f),
            new Vector2(-63.3f, -133.0f),
            new Vector2(-63.2f, -113.0f),
            new Vector2(-74.1f, -93.5f),
            new Vector2(-80.1f, -91.7f),
            new Vector2(-92.3f, -92.9f),
            new Vector2(-106.4f, -87.5f),
            new Vector2(-112.3f, -81.4f)
        };
        private static readonly Vector2[] TrailPoints2 =
        {
            new Vector2(-112.3f, -81.4f),
            new Vector2(-116.9f, -72.6f),
            new Vector2(-132.8f, -64.4f),
            new Vector2(-141.7f, -85.8f),
            new Vector2(-151.8f, -101.8f),
            new Vector2(-156.8f, -102.8f),
            new Vector2(-167.8f, -100.0f),
            new Vector2(-173.9f, -96.1f),
            new Vector2(-185.3f, -83.5f),
            new Vector2(-204.4f, -70.0f),
            new Vector2(-217.1f, -54.3f),
            new Vector2(-228.6f, -48.8f),
            new Vector2(-244.2f, -45.4f),
            new Vector2(-278.2f, -21.8f),
            new Vector2(-298.5f, -15.3f)
        };
        private static readonly Vector2[] TrailPoints3 =
        {
            new Vector2(-54.5f, -247.4f),
            new Vector2(-60.6f, -247.8f),
            new Vector2(-68.6f, -245.1f),
            new Vector2(-76.5f, -239.6f),
            new Vector2(-93.7f, -221.7f),
            new Vector2(-109.5f, -190.1f),
            new Vector2(-126.4f, -175.6f),
            new Vector2(-141.0f, -151.6f),
            new Vector2(-155.7f, -144.2f),
            new Vector2(-165.5f, -123.2f),
            new Vector2(-176.1f, -115.5f),
            new Vector2(-192.7f, -114.1f),
            new Vector2(-200.4f, -110.9f),
            new Vector2(-219.4f, -90.3f),
            new Vector2(-228.4f, -71.6f),
            new Vector2(-245.2f, -58.7f),
            new Vector2(-251.7f, -40.7f),
            new Vector2(-280.5f, -21.1f),
            new Vector2(-295.4f, -16.3f)
        };
        private static readonly Vector2[] TrailPoints4 =
        {
            new Vector2(31.8f, -331.0f),
            new Vector2(37.7f, -318.5f),
            new Vector2(37.8f, -294.1f),
            new Vector2(26.6f, -266.7f),
            new Vector2(24.8f, -254.4f),
            new Vector2(25.6f, -243.8f),
            new Vector2(31.2f, -232.1f),
            new Vector2(53.9f, -217.8f),
            new Vector2(56.5f, -214.4f),
            new Vector2(59.5f, -198.8f),
            new Vector2(58.2f, -190.6f),
            new Vector2(52.8f, -178.0f),
            new Vector2(52.5f, -166.7f),
            new Vector2(57.8f, -155.4f),
            new Vector2(70.2f, -145.0f)
        };
        private static readonly Vector2[] TrailPoints5 =
        {
            new Vector2(25.7f, -491.7f),
            new Vector2(36.9f, -489.6f),
            new Vector2(73.6f, -495.1f),
            new Vector2(91.3f, -487.7f),
            new Vector2(105.3f, -487.8f),
            new Vector2(111.5f, -479.5f),
            new Vector2(114.7f, -463.9f),
            new Vector2(119.8f, -458.1f),
            new Vector2(135.5f, -457.3f),
            new Vector2(149.7f, -450.0f),
            new Vector2(154.1f, -441.0f),
            new Vector2(167.8f, -428.0f),
            new Vector2(169.7f, -422.0f),
            new Vector2(169.2f, -414.1f),
            new Vector2(177.7f, -406.9f),
            new Vector2(179.3f, -394.8f),
            new Vector2(176.2f, -383.8f),
            new Vector2(155.2f, -363.2f),
            new Vector2(148.3f, -348.8f)
        };
        private static readonly Vector2[] TrailPoints6 =
        {
            new Vector2(532.6f, -73.8f),
            new Vector2(538.9f, -83.5f),
            new Vector2(538.7f, -89.9f),
            new Vector2(518.6f, -98.6f),
            new Vector2(516.0f, -102.7f),
            new Vector2(521.3f, -112.5f),
            new Vector2(522.9f, -130.8f),
            new Vector2(515.2f, -142.2f),
            new Vector2(514.1f, -147.6f),
            new Vector2(520.1f, -155.0f),
            new Vector2(524.6f, -165.1f),
            new Vector2(524.1f, -168.7f),
            new Vector2(517.3f, -173.1f),
            new Vector2(512.0f, -182.2f),
            new Vector2(497.1f, -195.5f),
            new Vector2(490.7f, -198.9f),
            new Vector2(478.9f, -198.3f),
            new Vector2(468.8f, -212.0f),
            new Vector2(457.8f, -219.8f),
            new Vector2(449.8f, -222.4f),
            new Vector2(443.8f, -222.1f),
            new Vector2(426.4f, -212.8f)
        };
        private static readonly Vector2[] TrailPoints7 =
        {
            new Vector2(-57.9f, -462.6f),
            new Vector2(-60.3f, -466.9f),
            new Vector2(-70.4f, -468.3f),
            new Vector2(-86.3f, -454.4f),
            new Vector2(-90.9f, -452.7f),
            new Vector2(-94.8f, -455.6f),
            new Vector2(-99.4f, -465.7f),
            new Vector2(-104.1f, -468.4f),
            new Vector2(-136.1f, -469.7f),
            new Vector2(-155.8f, -465.6f),
            new Vector2(-177.4f, -444.8f),
            new Vector2(-180.8f, -436.4f),
            new Vector2(-180.9f, -416.6f)
        };
        private static readonly Vector2[] TrailPoints8 =
        {
            new Vector2(-180.9f, -416.6f),
            new Vector2(-178.5f, -391.2f),
            new Vector2(-182.7f, -382.4f),
            new Vector2(-197.0f, -364.8f),
            new Vector2(-205.6f, -341.9f),
            new Vector2(-205.4f, -331.8f),
            new Vector2(-200.2f, -315.4f),
            new Vector2(-200.8f, -292.9f),
            new Vector2(-208.5f, -266.0f),
            new Vector2(-214.6f, -215.3f),
            new Vector2(-240.0f, -159.5f),
            new Vector2(-241.8f, -134.6f),
            new Vector2(-247.7f, -114.9f),
            new Vector2(-259.2f, -94.5f),
            new Vector2(-268.3f, -70.9f),
            new Vector2(-278.2f, -55.2f),
            new Vector2(-280.6f, -46.2f),
            new Vector2(-292.8f, -34.7f),
            new Vector2(-293.4f, -19.3f),
            new Vector2(-298.5f, -15.3f)
        };
        private static readonly Vector2[] TrailPoints9 =
        {
            new Vector2(-65.6f, -160.6f),
            new Vector2(-65.0f, -152.7f),
            new Vector2(-67.6f, -141.7f),
            new Vector2(-64.0f, -127.8f),
            new Vector2(-65.0f, -116.5f),
            new Vector2(-67.6f, -114.6f),
            new Vector2(-76.0f, -120.7f),
            new Vector2(-80.6f, -121.2f),
            new Vector2(-78.7f, -96.3f),
            new Vector2(-84.7f, -94.9f),
            new Vector2(-90.0f, -96.9f),
            new Vector2(-97.1f, -107.8f),
            new Vector2(-99.3f, -116.3f),
            new Vector2(-105.2f, -117.9f)
        };
        private static readonly Vector2[] TrailPoints10 =
        {
            new Vector2(361.4f, -26.7f),
            new Vector2(364.9f, -39.9f),
            new Vector2(362.4f, -43.1f),
            new Vector2(353.7f, -38.2f),
            new Vector2(328.0f, -13.7f),
            new Vector2(296.2f, 35.9f),
            new Vector2(270.7f, 55.1f),
            new Vector2(267.7f, 55.3f),
            new Vector2(262.4f, 51.6f),
            new Vector2(252.4f, 38.2f)
        };
        private static readonly Vector2[] TrailPoints11 =
        {
            new Vector2(365.3f, 4.5f),
            new Vector2(326.4f, 24.3f),
            new Vector2(306.7f, 29.1f),
            new Vector2(296.2f, 35.9f)
        };
        private static readonly Vector2[] TrailPoints12 =
        {
            new Vector2(364.7f, 49.4f),
            new Vector2(351.4f, 68.8f),
            new Vector2(312.3f, 107.4f),
            new Vector2(311.0f, 115.0f),
            new Vector2(308.0f, 119.1f),
            new Vector2(302.8f, 122.2f),
            new Vector2(283.2f, 124.5f),
            new Vector2(265.5f, 149.4f),
            new Vector2(246.6f, 159.4f),
            new Vector2(232.6f, 175.5f),
            new Vector2(206.8f, 192.2f)
        };
        private static readonly Vector2[] TrailPoints13 =
        {
            new Vector2(453.8f, 159.5f),
            new Vector2(456.3f, 158.9f),
            new Vector2(469.5f, 173.4f),
            new Vector2(470.5f, 190.5f),
            new Vector2(469.0f, 198.6f),
            new Vector2(461.1f, 202.0f),
            new Vector2(444.8f, 216.7f),
            new Vector2(438.3f, 225.5f),
            new Vector2(428.1f, 229.9f),
            new Vector2(416.9f, 228.9f),
            new Vector2(410.4f, 236.5f),
            new Vector2(411.7f, 253.8f),
            new Vector2(405.0f, 260.0f),
            new Vector2(383.4f, 290.2f),
            new Vector2(378.4f, 303.9f),
            new Vector2(365.5f, 310.2f)
        };
        private static readonly Vector2[] TrailPoints14 =
        {
            new Vector2(383.1f, 16.7f),
            new Vector2(366.9f, 40.4f),
            new Vector2(364.2f, 57.7f),
            new Vector2(355.0f, 74.8f),
            new Vector2(353.5f, 86.1f),
            new Vector2(354.2f, 96.0f),
            new Vector2(360.8f, 115.2f),
            new Vector2(364.7f, 140.6f),
            new Vector2(370.0f, 146.5f),
            new Vector2(378.3f, 147.8f)
        };
        private static readonly Vector2[] TrailPoints15 =
        {
            new Vector2(406.3f, -9.5f),
            new Vector2(416.2f, -9.9f),
            new Vector2(419.4f, -6.9f),
            new Vector2(420.1f, -0.4f),
            new Vector2(417.1f, 19.2f),
            new Vector2(414.3f, 24.2f),
            new Vector2(392.3f, 42.3f),
            new Vector2(379.2f, 69.0f),
            new Vector2(391.6f, 104.1f),
            new Vector2(393.7f, 126.9f),
            new Vector2(383.1f, 148.4f)
        };
        private static readonly Vector2[] TrailPoints16 =
        {
            new Vector2(403.0f, -8.8f),
            new Vector2(400.3f, -11.6f),
            new Vector2(387.2f, -15.1f),
            new Vector2(382.5f, -28.7f),
            new Vector2(383.8f, -42.2f),
            new Vector2(389.5f, -63.5f),
            new Vector2(399.5f, -88.8f),
            new Vector2(415.7f, -113.8f),
            new Vector2(423.2f, -129.5f),
            new Vector2(429.1f, -158.1f),
            new Vector2(452.1f, -206.7f),
            new Vector2(451.7f, -221.6f)
        };
        private static readonly Vector2[] TrailPoints17 =
        {
            new Vector2(568.6f, -75.4f),
            new Vector2(604.6f, -61.5f),
            new Vector2(612.0f, -57.7f),
            new Vector2(617.7f, -51.4f),
            new Vector2(626.0f, -26.0f),
            new Vector2(627.9f, 7.9f)
        };
        private static readonly Vector2[] TrailPoints18 =
        {
            new Vector2(493.5f, -34.8f),
            new Vector2(504.4f, -33.8f),
            new Vector2(510.7f, -21.8f),
            new Vector2(511.1f, -1.2f),
            new Vector2(506.7f, 21.0f),
            new Vector2(470.7f, 64.0f),
            new Vector2(461.2f, 64.2f),
            new Vector2(448.9f, 76.4f),
            new Vector2(445.4f, 84.2f),
            new Vector2(439.3f, 111.2f),
            new Vector2(435.9f, 116.9f),
            new Vector2(430.7f, 119.9f),
            new Vector2(419.1f, 121.8f),
            new Vector2(406.9f, 133.6f),
            new Vector2(391.2f, 140.4f),
            new Vector2(385.1f, 148.7f)
        };
        private static readonly Vector2[] TrailPoints19 =
        {
            new Vector2(270.7f, 55.1f),
            new Vector2(267.2f, 57.3f),
            new Vector2(265.3f, 61.9f),
            new Vector2(266.3f, 89.1f),
            new Vector2(268.7f, 102.1f),
            new Vector2(276.4f, 122.9f),
            new Vector2(290.1f, 153.2f),
            new Vector2(290.3f, 160.4f),
            new Vector2(287.6f, 169.9f),
            new Vector2(298.9f, 186.2f),
            new Vector2(307.2f, 187.5f),
            new Vector2(310.6f, 192.3f),
            new Vector2(280.6f, 191.6f),
            new Vector2(275.0f, 186.1f),
            new Vector2(272.3f, 177.4f),
            new Vector2(266.8f, 172.3f),
            new Vector2(263.1f, 170.6f),
            new Vector2(255.6f, 173.7f),
            new Vector2(248.8f, 170.2f),
            new Vector2(236.2f, 146.9f),
            new Vector2(232.0f, 147.0f),
            new Vector2(233.1f, 154.7f),
            new Vector2(231.2f, 156.7f),
            new Vector2(227.6f, 150.4f),
            new Vector2(220.6f, 145.4f),
            new Vector2(217.0f, 165.1f),
            new Vector2(220.2f, 190.6f),
            new Vector2(225.0f, 200.4f),
            new Vector2(222.5f, 201.0f),
            new Vector2(209.1f, 194.0f),
            new Vector2(199.5f, 181.3f),
            new Vector2(197.3f, 181.5f),
            new Vector2(198.4f, 191.4f),
            new Vector2(194.5f, 202.2f),
            new Vector2(200.4f, 224.1f),
            new Vector2(198.6f, 226.0f),
            new Vector2(173.9f, 208.8f),
            new Vector2(165.6f, 193.8f),
            new Vector2(155.0f, 181.3f),
            new Vector2(149.4f, 169.7f)
        };
        private static readonly Vector2[] TrailPoints20 =
        {
            new Vector2(627.9f, 7.9f),
            new Vector2(622.8f, 41.5f),
            new Vector2(611.1f, 73.6f),
            new Vector2(590.4f, 103.9f),
            new Vector2(568.9f, 149.2f),
            new Vector2(551.1f, 181.2f),
            new Vector2(540.4f, 195.7f),
            new Vector2(527.2f, 202.4f),
            new Vector2(477.9f, 259.2f),
            new Vector2(470.2f, 262.2f),
            new Vector2(461.6f, 260.6f),
            new Vector2(456.9f, 262.5f),
            new Vector2(452.4f, 261.6f),
            new Vector2(440.7f, 268.6f),
            new Vector2(435.9f, 276.8f),
            new Vector2(437.7f, 290.5f),
            new Vector2(432.9f, 297.7f),
            new Vector2(430.0f, 298.6f)
        };

        internal static readonly TrailRoute[] Trails =
        {
            // OSM 88149162 | Burnt Stew Trail | 2091 m to 1626 m, 27 points
            new TrailRoute("Burnt Stew Trail", -3.6f, -496.5f, 172.5f, -380.2f, TrailPoints0),
            // OSM 1175040271 | Dave Murray Downhill - Upper | 1674 m to 1240 m, 12 points
            new TrailRoute("Dave Murray Downhill - Upper", -8.3f, -205.5f, -112.3f, -81.4f, TrailPoints1),
            // OSM 48083138 | Dave Murray Downhill - Lower | 1240 m to 663 m, 15 points
            new TrailRoute("Dave Murray Downhill - Lower", -112.3f, -81.4f, -298.5f, -15.3f, TrailPoints2),
            // OSM 47941294 | Franz's | 1586 m to 667 m, 19 points
            new TrailRoute("Franz's", -54.5f, -247.4f, -295.4f, -16.3f, TrailPoints3),
            // OSM 29166969 | Ego Bowl | 1826 m to 1422 m, 15 points
            new TrailRoute("Ego Bowl", 31.8f, -331.0f, 70.2f, -145.0f, TrailPoints4),
            // OSM 76146758 | Harmony Ridge | 2103 m to 1580 m, 19 points
            new TrailRoute("Harmony Ridge", 25.7f, -491.7f, 148.3f, -348.8f, TrailPoints5),
            // OSM 49423143 | Cloud Nine | 2231 m to 1664 m, 22 points
            new TrailRoute("Cloud Nine", 532.6f, -73.8f, 426.4f, -212.8f, TrailPoints6),
            // OSM 33202693 | Peak to Creek - Upper | 2169 m to 1698 m, 13 points
            new TrailRoute("Peak to Creek - Upper", -57.9f, -462.6f, -180.9f, -416.6f, TrailPoints7),
            // OSM 474638482 | Peak to Creek - Lower | 1698 m to 663 m, 20 points
            new TrailRoute("Peak to Creek - Lower", -180.9f, -416.6f, -298.5f, -15.3f, TrailPoints8),
            // OSM 48083141 | Bear Cub - Lower | 1524 m to 1300 m, 14 points
            new TrailRoute("Bear Cub - Lower", -65.6f, -160.6f, -105.2f, -117.9f, TrailPoints9),
            // OSM 33213610 | Easy Out | 1816 m to 1537 m, 10 points
            new TrailRoute("Easy Out", 361.4f, -26.7f, 252.4f, 38.2f, TrailPoints10),
            // OSM 39993402 | Catskinner | 1846 m to 1626 m, 4 points
            new TrailRoute("Catskinner", 365.3f, 4.5f, 296.2f, 35.9f, TrailPoints11),
            // OSM 359277942 | Cruiser | 1784 m to 1143 m, 11 points
            new TrailRoute("Cruiser", 364.7f, 49.4f, 206.8f, 192.2f, TrailPoints12),
            // OSM 62252090 | Ridge Runner | 1825 m to 1348 m, 16 points
            new TrailRoute("Ridge Runner", 453.8f, 159.5f, 365.5f, 310.2f, TrailPoints13),
            // OSM 33198965 | Wishbone | 1865 m to 1545 m, 10 points
            new TrailRoute("Wishbone", 383.1f, 16.7f, 378.3f, 147.8f, TrailPoints14),
            // OSM 33198969 | Jersey Cream | 1915 m to 1542 m, 11 points
            new TrailRoute("Jersey Cream", 406.3f, -9.5f, 383.1f, 148.4f, TrailPoints15),
            // OSM 39993401 | 7th Avenue | 1911 m to 1709 m, 12 points
            new TrailRoute("7th Avenue", 403.0f, -8.8f, 451.7f, -221.6f, TrailPoints16),
            // OSM 1315102975 | Blackcomb Glacier | 2275 m to 1918 m, 6 points
            new TrailRoute("Blackcomb Glacier", 568.6f, -75.4f, 627.9f, 7.9f, TrailPoints17),
            // OSM 33204975 | Glacier Drive | 2226 m to 1543 m, 16 points
            new TrailRoute("Glacier Drive", 493.5f, -34.8f, 385.1f, 148.7f, TrailPoints18),
            // OSM 33205314 | Green Line | 1549 m to 1008 m, 40 points
            new TrailRoute("Green Line", 270.7f, 55.1f, 149.4f, 169.7f, TrailPoints19),
            // OSM 33199484 | Glacier Road | 1918 m to 1417 m, 18 points
            new TrailRoute("Glacier Road", 627.9f, 7.9f, 430.0f, 298.6f, TrailPoints20),
        };
    }
}