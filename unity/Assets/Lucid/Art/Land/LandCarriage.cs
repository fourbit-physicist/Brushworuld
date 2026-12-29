using UnityEngine;

namespace Lucid.Art
{
    /// The ride between places: one horse and an open blue wagon, as in his harvest. It goes by the road and nobody drives,
    /// since the horse knows the way. Everything that moves follows from how far it has gone, so a hoof that is down stays
    /// where it is on the road and a wheel never slips.
    public sealed class LandCarriage
    {
        const float Front = 1.9f, Ahead = 4.35f, Crown = 0.16f;       // from the back axle to the front one, and to the horse; how high the road lies
        const float Hip = 1.02f, Upper = 0.51f, Lower = 0.527f;
        const float Gather = 0.55f;                                    // meters a second faster each second, soft enough to sit through

        sealed class Leg { public Transform upper, lower, hoof; public Vector3 hip; public float phaseTrot, phaseWalk; public bool front, stands; }

        readonly PainterLand land;
        readonly Transform root, pole, horse, body, neck, tail;
        readonly Transform[] wheels = new Transform[4];
        readonly Leg[] legs = new Leg[4];
        LandWay way;
        float gone, speed;

        /// Told each time a hoof comes down on the road while it goes: where, and 0 for a walk to 1 for a trot.
        public System.Action<Vector3, float> Landed;
        bool goes;

        /// Where feet stand in the wagon, facing ahead. Someone seated or standing is put here and carried.
        public readonly Transform Floor;
        public Transform Root => root;
        public Transform Horse => horse;
        public bool Moving => !waits && way != null && gone < way.Length - 0.01f;
        public float Left => way != null ? way.Length - gone : 0f;
        public float Speed => speed;

        public LandCarriage(PainterLand land, Transform parent)
        {
            this.land = land;
            root = Pivot(parent, "Carriage", Vector3.zero);
            Floor = Pivot(root, "Floor", new Vector3(0f, 0.80f, 0.75f));
            Made(root, Wagon);
            pole = Pivot(root, "Pole", new Vector3(0f, 0f, Front));
            Made(pole, Shafts);
            for (var i = 0; i < 4; i++)
            {
                var back = i < 2;
                float r = back ? 0.56f : 0.42f, side = i % 2 * 2 - 1;
                wheels[i] = Pivot(back ? root : pole, "Wheel", new Vector3(side * 0.74f, r, 0f));
                Made(wheels[i], m => Wheel(m, r));
            }
            horse = Pivot(parent, "Horse", Vector3.zero);
            body = Pivot(horse, "Body", Vector3.zero);
            Made(body, Trunk);
            neck = Pivot(body, "Neck", new Vector3(0f, 1.28f, 0.60f));
            Made(neck, Head);
            tail = Pivot(body, "Tail", new Vector3(0f, 1.24f, -0.78f));
            Made(tail, m => { for (var k = 0; k < 9; k++) m.Limb("yh-hair", new Vector3(0f, 0f, 0.02f), new Vector3((k - 4) * 0.022f, -0.70f - 0.04f * (k % 3), -0.12f), 0.032f, 0.007f, new Vector3(0f, 0.05f, -0.09f), 6); });
            for (var i = 0; i < 4; i++)
            {
                var front = i < 2;
                float side = i % 2 * 2 - 1;
                var leg = legs[i] = new Leg
                {
                    front = front, hip = new Vector3(side * 0.15f, Hip, front ? 0.46f : -0.56f),
                    upper = Pivot(horse, "Leg", Vector3.zero), lower = Pivot(horse, "Shin", Vector3.zero), hoof = Pivot(horse, "Hoof", Vector3.zero),
                    // At a trot the legs go in pairs across, the hind one down a moment before the front; at a walk one after another.
                    phaseTrot = (front == side > 0f ? 0f : 0.5f) - (front ? 0.05f : 0f), phaseWalk = (front ? 0.25f : 0f) + (side > 0f ? 0.5f : 0f),
                };
                Made(leg.upper, m =>
                {
                    m.Loft("yh-horse", new[] { V(0f, 0.20f, 0f), V(0f, 0.06f, 0f), V(0f, -0.16f, front ? 0.01f : 0.02f), V(0f, -0.34f, 0f), V(0f, -Upper, 0f) },
                        front ? new[] { new Vector2(0.06f, 0.09f), new Vector2(0.105f, 0.155f), new Vector2(0.090f, 0.120f), new Vector2(0.064f, 0.074f), new Vector2(0.052f, 0.056f) }
                              : new[] { new Vector2(0.08f, 0.12f), new Vector2(0.135f, 0.215f), new Vector2(0.115f, 0.165f), new Vector2(0.070f, 0.085f), new Vector2(0.050f, 0.060f) }, Vector3.down, 14, 4);
                    m.Ball("yh-horse", Vector3.down * Upper, new Vector3(0.060f, 0.072f, 0.064f), i, 0f, false, 7, 10);
                });
                Made(leg.lower, m => m.Limb("yh-horse", Vector3.zero, Vector3.down * (Lower - 0.07f), 0.052f, 0.036f, Vector3.zero, 9));
                Made(leg.hoof, m => m.Turned("yh-iron", Vector3.zero, new[] { new Vector2(0.074f, 0f), new Vector2(0.050f, 0.10f), new Vector2(0.001f, 0.11f) }, 11));
            }
        }

        bool waits = true;

        /// From one place's stop to another's. False when no road leads there, and then nothing moves.
        public bool Go(string from, string to) => Go(LandWay.Between(land, from, to));

        /// From where it stands to the road nearest a spot.
        public bool Go(Vector2 to) => Go(LandWay.Between(land, new Vector2(root.localPosition.x, root.localPosition.z), to));

        bool Go(LandWay next)
        {
            if (next == null) return false;
            way = next;
            waits = false;
            gone = speed = 0f;
            Put();
            return true;
        }

        /// Stands and waits on the road nearest to a spot, facing along it.
        public void Wait(Vector2 near)
        {
            var on = land.OnRoad(near, out var a, out var b);
            // Toward the longer half of that stretch, so that horse and wagon both stand on it.
            var toward = (a - on).sqrMagnitude > (b - on).sqrMagnitude ? a : b;
            way = LandWay.Straightly(on, toward);
            gone = speed = 0f;
            waits = true;
            Put();
        }

        public LandWay Way => way;

        public void Tick(float dt)
        {
            if (way == null || waits) return;
            // It gathers speed, and slows in time to stop where it should.
            var may = Mathf.Min(land.speed, Mathf.Sqrt(2f * Gather * Mathf.Max(0f, way.Length - gone)) + 0.02f);
            speed = Mathf.Min(speed + Gather * dt, may);
            gone = Mathf.Min(way.Length, gone + speed * dt);
            if (way.Length - gone < 0.01f) speed = 0f;
            goes = true;
            Put();
            goes = false;
        }

        /// For a picture: as it stands after so many meters, at the pace it would have there.
        public void At(float meters)
        {
            gone = Mathf.Clamp(meters, 0f, way.Length);
            speed = Mathf.Min(land.speed, Mathf.Sqrt(2f * Gather * Mathf.Min(gone, way.Length - gone)));
            Put();
        }

        Vector3 On(float d)
        {
            var at = way.At(d);
            return new Vector3(at.x, land.Ground(at.x, at.y) + Crown, at.y);
        }

        void Put()
        {
            Vector3 back = On(gone), front = On(gone + Front), mount = On(gone + Ahead);
            root.localPosition = back;
            root.localRotation = Quaternion.LookRotation(front - back, Vector3.up);
            var lead = root.InverseTransformPoint(root.parent.TransformPoint(mount)) - new Vector3(0f, 0f, Front);
            pole.localRotation = Quaternion.LookRotation(lead, Vector3.up);
            for (var i = 0; i < 4; i++) wheels[i].localRotation = Quaternion.Euler((gone / (i < 2 ? 0.56f : 0.42f) * Mathf.Rad2Deg) % 360f, 0f, 0f);
            horse.localPosition = mount;
            horse.localRotation = Quaternion.LookRotation(On(gone + Ahead + 0.6f) - On(gone + Ahead - 0.6f), Vector3.up);
            Gait();
        }

        void Gait()
        {
            // Below two and a half meters a second it walks; the stride lengthens with the pace.
            float trot = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.9f, 2.9f, speed)), going = Mathf.Clamp01(speed / 0.8f);
            float stride = Mathf.Lerp(1.7f, 2.8f, trot), down = Mathf.Lerp(0.60f, 0.34f, trot), beat = Beat();
            // It rises twice in a stride at a trot, once for each pair.
            var bounce = 0.035f * trot * Mathf.Sin(4f * Mathf.PI * beat - 0.6f);
            body.localPosition = Vector3.up * (bounce - 0.02f * trot);
            body.localRotation = Quaternion.Euler(0.8f * going * Mathf.Sin(4f * Mathf.PI * beat), 0f, 1.2f * going * (1f - trot) * Mathf.Sin(2f * Mathf.PI * beat));
            neck.localRotation = Quaternion.Euler(4f - 6f * trot + going * (3.5f - 2f * trot) * Mathf.Sin(4f * Mathf.PI * beat + 0.9f), 0f, 0f);
            tail.localRotation = Quaternion.Euler(14f * trot, 5f * Mathf.Sin(2f * Mathf.PI * beat), 0f);
            foreach (var leg in legs)
            {
                var p = Mathf.Repeat(beat + Mathf.Lerp(leg.phaseWalk, leg.phaseTrot, trot), 1f);
                float reach = stride * down * 0.5f, z, lift = 0f;
                if (p < down) z = Mathf.Lerp(reach, -reach, p / down);
                else
                {
                    var t = (p - down) / (1f - down);
                    z = Mathf.Lerp(-reach, reach, Mathf.SmoothStep(0f, 1f, t));
                    lift = Mathf.Sin(Mathf.PI * t) * Mathf.Lerp(0.12f, 0.24f, trot);
                }
                z *= going;
                lift *= going;
                // The shoulder and the haunch swing along with the leg, which is how a horse reaches so far.
                var hip = body.localRotation * leg.hip + body.localPosition + new Vector3(0f, 0f, z * 0.5f);
                var foot = new Vector3(leg.hip.x, 0.08f + lift, leg.hip.z + z);
                var to = foot - hip;
                var far = Mathf.Min(to.magnitude, Upper + Lower - 0.07f - 0.004f);
                float shin = Lower - 0.07f, c = (Upper * Upper + far * far - shin * shin) / (2f * Upper * far);
                var along = to.normalized;
                // A knee bends forward and a hock back.
                var across = new Vector3(0f, -along.z, along.y) * (leg.front ? -1f : 1f);
                var knee = hip + (along * Mathf.Clamp(c, -1f, 1f) + across * Mathf.Sqrt(Mathf.Max(0f, 1f - c * c))) * Upper;
                var end = hip + along * far;
                leg.upper.localPosition = hip;
                leg.upper.localRotation = Quaternion.FromToRotation(Vector3.down, knee - hip);
                leg.lower.localPosition = knee;
                leg.lower.localRotation = Quaternion.FromToRotation(Vector3.down, end - knee);
                leg.hoof.localPosition = end - Vector3.up * 0.08f;
                leg.hoof.localRotation = Quaternion.Euler(lift * 190f, 0f, 0f);
                if (goes && p < down && !leg.stands) Landed?.Invoke(leg.hoof.position, trot);
                leg.stands = p < down;
            }
        }

        /// How many strides it has taken. While it gathers speed and slows, the stride is shorter, so it takes more of them.
        float Beat()
        {
            // A walk until it goes fast enough to trot, and a walk again before it stops.
            float change = 2.4f * 2.4f / (2f * Gather), total = way.Length, middle = Mathf.Max(0f, total - 2f * change);
            float first = Mathf.Min(gone, change), second = Mathf.Clamp(gone - change, 0f, middle), third = Mathf.Max(0f, gone - change - middle);
            return first / 1.7f + second / 2.8f + third / 1.7f;
        }

        // ---- shapes ----

        static Transform Pivot(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        static void Made(Transform under, System.Action<ArtMesh> shape)
        {
            var m = new ArtMesh();
            m.Zone("soft things");
            shape(m);
            m.Build(under);
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static void Wagon(ArtMesh m)
        {
            m.Board("yh-plank", V(0f, 0.77f, 0.85f), V(1.16f, 0.06f, 2.5f));
            for (var side = -1; side <= 1; side += 2)
            {
                // The sides lean out a little and are open between their rails, so one sees the fields go by.
                m.Bar("yh-cart", V(side * 0.60f, 0.86f, -0.40f), V(side * 0.60f, 0.86f, 2.10f), 0.09f);
                m.Bar("yh-cart", V(side * 0.68f, 1.30f, -0.45f), V(side * 0.68f, 1.30f, 2.15f), 0.06f);
                for (var k = 0; k < 8; k++) { var z = -0.36f + k * 0.35f; m.Bar("yh-cart", V(side * 0.60f, 0.84f, z), V(side * 0.68f, 1.31f, z), 0.045f); }
                m.Bar("yh-wood", V(side * 0.42f, 0.66f, -0.30f), V(side * 0.42f, 0.66f, 2.05f), 0.09f);
            }
            m.Bar("yh-cart", V(-0.68f, 1.30f, 2.15f), V(0.68f, 1.30f, 2.15f), 0.06f);
            m.Board("yh-cart", V(0f, 1.05f, 2.12f), V(1.24f, 0.44f, 0.05f));
            // A bench across the back with a sack of straw on it.
            m.Board("yh-plank", V(0f, 1.24f, 0.02f), V(1.20f, 0.05f, 0.42f));
            for (var side = -1; side <= 1; side += 2) m.Bar("yh-wood", V(side * 0.48f, 0.80f, 0.02f), V(side * 0.48f, 1.22f, 0.02f), 0.06f);
            m.Ball("yh-straw", V(0f, 1.29f, 0.02f), V(0.54f, 0.06f, 0.20f), 3, 0.2f, false, 8, 14);
            m.Bar("yh-iron", V(-0.74f, 0.56f, 0f), V(0.74f, 0.56f, 0f), 0.06f);
        }

        static void Shafts(ArtMesh m)
        {
            m.Bar("yh-iron", V(-0.74f, 0.42f, 0f), V(0.74f, 0.42f, 0f), 0.06f);
            m.Bar("yh-wood", V(-0.42f, 0.60f, 0.10f), V(0.42f, 0.60f, 0.10f), 0.08f);
            for (var side = -1; side <= 1; side += 2)
            {
                m.Limb("yh-wood", V(side * 0.42f, 0.60f, 0.10f), V(side * 0.34f, 1.05f, 2.95f), 0.038f, 0.026f, V(0f, -0.08f, 0f), 7);
                // The reins lie over the front board and wait for a hand.
                m.Limb("yh-walnut", V(side * 0.16f, 1.34f, 0.24f), V(side * 0.15f, 1.72f, 3.18f), 0.007f, 0.007f, V(0f, -0.16f, 0f), 5);
            }
        }

        static void Wheel(ArtMesh m, float r)
        {
            for (var k = 0; k < 18; k++)
            {
                Vector3 O(int q, float s) => V(0f, Mathf.Cos(q * 0.349066f), Mathf.Sin(q * 0.349066f)) * s;
                m.Bar("yh-iron", O(k, r - 0.018f), O(k + 1, r - 0.018f), 0.036f);
                m.Bar("yh-cart", O(k, r - 0.055f), O(k + 1, r - 0.055f), 0.050f);
                if (k % 2 == 0) m.Bar("yh-orange", Vector3.zero, O(k, r - 0.06f), 0.030f);
            }
            m.Ball("yh-cart", Vector3.zero, V(0.10f, 0.075f, 0.075f), 0, 0f, false, 6, 10);
        }

        static void Trunk(ArtMesh m)
        {
            // Croup, back, belly and chest: round behind, a little hollow over the back, deep before the forelegs.
            Vector3[] back = { V(0f, 1.20f, -0.90f), V(0f, 1.21f, -0.84f), V(0f, 1.20f, -0.66f), V(0f, 1.17f, -0.40f), V(0f, 1.13f, -0.08f), V(0f, 1.13f, 0.26f), V(0f, 1.17f, 0.52f), V(0f, 1.20f, 0.72f), V(0f, 1.20f, 0.80f) };
            Vector2[] round = { new Vector2(0.03f, 0.04f), new Vector2(0.17f, 0.17f), new Vector2(0.275f, 0.265f), new Vector2(0.290f, 0.285f), new Vector2(0.305f, 0.300f), new Vector2(0.290f, 0.315f), new Vector2(0.240f, 0.300f), new Vector2(0.150f, 0.200f), new Vector2(0.03f, 0.05f) };
            m.Loft("yh-horse", back, round, Vector3.forward, 26, 6);
            Vector3 Collar(float a) => V(0.28f * Mathf.Sin(a), 1.20f + 0.35f * Mathf.Cos(a), 0.52f + 0.05f * Mathf.Cos(a));
            for (var k = 0; k < 20; k++) m.Limb("yh-walnut", Collar(k * 0.31416f), Collar((k + 1) * 0.31416f), 0.040f, 0.040f, Vector3.zero, 7);
            for (var side = -1; side <= 1; side += 2) m.Bar("yh-walnut", V(side * 0.29f, 1.12f, 0.50f), V(side * 0.33f, 1.05f, -0.75f), 0.035f);
            // The strap over the back that carries the shafts.
            for (var k = 0; k < 10; k++)
            {
                Vector3 O(float a) => V(0.31f * Mathf.Sin(a), 1.13f + 0.345f * Mathf.Cos(a), 0.05f);
                m.Limb("yh-walnut", O(-1.6f + k * 0.32f), O(-1.28f + k * 0.32f), 0.022f, 0.022f, Vector3.zero, 6);
            }
        }

        static void Head(ArtMesh m)
        {
            Vector3[] line = { V(0f, -0.12f, -0.10f), V(0f, 0.06f, 0.05f), V(0f, 0.26f, 0.18f), V(0f, 0.44f, 0.27f), V(0f, 0.58f, 0.34f) };
            Vector2[] round = { new Vector2(0.15f, 0.21f), new Vector2(0.125f, 0.20f), new Vector2(0.095f, 0.15f), new Vector2(0.078f, 0.115f), new Vector2(0.068f, 0.09f) };
            m.Loft("yh-horse", line, round, V(0f, 1f, 0.6f), 18, 5);
            // From the poll down to the lips.
            Vector3 poll = V(0f, 0.62f, 0.32f), down = V(0f, -0.70f, 0.714f);
            Vector3 H(float t) => poll + down * t;
            m.Loft("yh-horse", new[] { H(-0.04f), H(0.05f), H(0.15f), H(0.28f), H(0.40f), H(0.47f) },
                new[] { new Vector2(0.045f, 0.05f), new Vector2(0.080f, 0.095f), new Vector2(0.084f, 0.125f), new Vector2(0.060f, 0.090f), new Vector2(0.052f, 0.068f), new Vector2(0.046f, 0.058f) }, down, 16, 4);
            m.Ball("yh-muzzle", H(0.485f) + V(0f, -0.005f, 0f), V(0.050f, 0.058f, 0.056f), 1, 0f, false, 9, 12);
            for (var side = -1; side <= 1; side += 2)
            {
                m.Ball("yh-iron", H(0.13f) + V(side * 0.076f, 0.030f, 0.030f), V(0.013f, 0.019f, 0.022f), 0, 0f, false, 7, 10);
                m.Ball("yh-iron", H(0.50f) + V(side * 0.036f, 0.022f, 0.026f), V(0.010f, 0.015f, 0.012f), 0, 0f, false, 5, 8);
                m.Loft("yh-horse", new[] { V(side * 0.05f, 0.64f, 0.31f), V(side * 0.057f, 0.70f, 0.31f), V(side * 0.063f, 0.75f, 0.315f), V(side * 0.066f, 0.79f, 0.32f) },
                    new[] { new Vector2(0.022f, 0.018f), new Vector2(0.030f, 0.020f), new Vector2(0.021f, 0.014f), new Vector2(0.002f, 0.002f) }, Vector3.up, 9, 3);
                m.Limb("yh-walnut", H(0.04f) + V(side * 0.082f, 0.01f, 0.01f), H(0.36f) + V(side * 0.060f, 0f, 0f), 0.010f, 0.010f, V(side * 0.010f, 0f, 0f), 5);
            }
            for (var k = 0; k < 110; k++)
            {
                float v = k / 109f, odd = Mathf.Repeat(k * 0.618f, 1f);
                var crest = Vector3.Lerp(V(0f, 0.12f, -0.12f), V(0f, 0.66f, 0.24f), v);
                m.Limb("yh-hair", crest, crest + V(-Mathf.Lerp(0.16f, 0.10f, v), -0.17f - 0.09f * odd, 0.02f + 0.07f * odd), 0.014f, 0.004f, V(-0.05f, 0.055f, 0f), 5);
            }
            for (var k = 0; k < 9; k++) m.Limb("yh-hair", V((k - 4) * 0.010f, 0.69f, 0.33f), H(0.16f) + V((k - 4) * 0.014f, 0.09f, 0.08f), 0.010f, 0.003f, V(0f, 0.01f, 0.02f), 5);
        }
    }
}
