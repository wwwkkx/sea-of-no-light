using System;

namespace Wspace.Flight
{
    /// <summary>
    /// Double-precision flight over a celestial body's mean-radius sphere. The sampler
    /// receives body, latitude and east longitude in degrees and returns signed metres.
    /// The carried radial and tangent vectors are independent of the map seam and poles.
    /// </summary>
    public sealed partial class PlanetPilot
    {
        public const double MinimumClearance = 2;
        public const double OrbitThreshold = 68000;
        public static double OrbitLimit(int body) => Celestial.Star(body)?192000000:OrbitThreshold;
        public static double Lowest(int body) => Celestial.Star(body)?80000:MinimumClearance;
        double GuidanceLimit => OrbitLimit(Body);
        const double Rad = FlightMath.Rad;
        const double TerrainLag = .18;

        readonly Func<int, double, double, double> sample;
        internal Func<int, double, double, double> Sampler => sample;
        // Only for manual terrestrial flight. A camera code and a surveyed
        // pose reproduce the exact clearance until the pilot starts moving.
        internal Func<PlanetPilot,double> TreeCover {get;set;}
        // Set only while the renderer interpolates elevation pages.
        // A change in the datum at a fixed footprint is not a flown cliff.
        internal bool RefiningTerrain {get;set;}
        bool avoidCrowns;
        double crownLift;
        D3 facing;
        double requestedHeight, wheel, authoredOrbitPitch;
        bool flyToLens;
        double elapsed, duration, startHeight, finishHeight, startPitch, finishPitch, transitGround;
        double acceleration;

        public int Body { get; private set; }
        public double Latitude { get; private set; }
        public double Longitude { get; private set; }
        public double Heading { get; private set; }
        public double Pitch { get; private set; }
        public double Altitude { get; private set; }
        public double Ground { get; private set; }
        public double Clearance { get { return Altitude - Ground; } }
        /// <summary>Mean ground-track speed over the last step in metres per second.</summary>
        public double Speed { get; private set; }
        public bool IsTransit { get; private set; }
        public bool IsOrbit { get { return Clearance >= GuidanceLimit; } }
        /// <summary>Manual wheel and vertical throttle stop above terrain or the 1-bar cloud level.</summary>
        public double ManualMinimum => Celestial.Star(Body) ? 180000 :
            Celestial.CloudWorld(Body) ? 96 : 18 + crownLift;
        public D3 East { get; private set; }
        public D3 Radial { get; private set; }
        public D3 North { get; private set; }

        double Radius { get { return Celestial.Radius(Body); } }
        double Bound(double height) { return FlightMath.Clamp(height, Lowest(Body), 40 * Radius); }

        public PlanetPilot(Func<int, double, double, double> sample)
        {
            if (sample == null) throw new ArgumentNullException(nameof(sample));
            this.sample = sample;
            Set(0, 0, 0, 2 * Radius, 0, -90);
        }

        static double Signed(double angle)
        {
            angle %= 360;
            return angle < -180 ? angle + 360 : angle >= 180 ? angle - 360 : angle;
        }

        static double Bearing(double angle)
        {
            angle %= 360;
            if (angle < 0) angle += 360;
            return angle >= 360 ? 0 : angle;
        }

        static double Dot(D3 a, D3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }
        static D3 Unit(D3 v) { return (1 / Math.Sqrt(Dot(v, v))) * v; }
        static D3 Cross(D3 a, D3 b)
        {
            return new D3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        }

        public static D3 Direction(double latitude, double longitude)
        {
            if (latitude >= 90) return new D3(0, 1, 0);
            if (latitude <= -90) return new D3(0, -1, 0);
            double h = Math.Cos(latitude * Rad), lon = Signed(longitude) * Rad;
            return new D3(h * Math.Sin(lon), Math.Sin(latitude * Rad), -h * Math.Cos(lon));
        }

        // atan2 retains the horizontal component at sub-metre distances from a pole.
        // At the singularity the incoming meridian defines east for the compass.
        void Coordinates(D3 position, out double latitude, out double longitude)
        {
            double horizontal = Math.Sqrt(position.X * position.X + position.Z * position.Z);
            latitude = Math.Atan2(position.Y, horizontal) / Rad;
            longitude = horizontal < 1e-14 ? Longitude : Signed(Math.Atan2(position.X, -position.Z) / Rad);
        }

        void Basis()
        {
            double lon = Longitude * Rad;
            East = new D3(Math.Cos(lon), 0, Math.Sin(lon));
            North = Cross(East, Radial);
        }

        void SetHeading(double heading)
        {
            Heading = Bearing(heading);
            facing = Math.Sin(Heading * Rad) * East + Math.Cos(Heading * Rad) * North;
        }

        double Elevation(double latitude, double longitude, double fallback)
        {
            double value = sample(Body, latitude, longitude);
            return FlightMath.Finite(value) && Math.Abs(value) < 100000 ? value : fallback;
        }

        /// <summary>Install an explicit stationary pose. Clearance is metres above the sampled terrain.</summary>
        public void Set(int body, double latitude, double longitude, double clearance, double heading, double pitch)
        {
            if (!Celestial.Geographic(body)) throw new ArgumentOutOfRangeException(nameof(body));
            if (!FlightMath.Finite(latitude) || !FlightMath.Finite(longitude) || !FlightMath.Finite(clearance)
                || !FlightMath.Finite(heading) || !FlightMath.Finite(pitch))
                throw new ArgumentException("The flight pose must be finite.");
            Body = body;
            Latitude = FlightMath.Clamp(latitude, -90, 90);
            Longitude = Signed(longitude);
            Radial = Direction(Latitude, Longitude);
            Basis();
            SetHeading(heading);
            Pitch = FlightMath.Clamp(pitch, -90, 90);
            Ground = Elevation(Latitude, Longitude, 0);
            requestedHeight = Bound(clearance);
            Altitude = Ground + requestedHeight;
            IsTransit = centering = flyToLens = false;
            // Existing camera codes and recorded flights include near-nadir
            // lenses. A guided round trip preserves their exact point and lens.
            freeLook = IsOrbit && Pitch > -88;
            authoredOrbitPitch = IsOrbit && !freeLook ? Pitch : -90;
            wheel = Speed = crownLift = 0;
            avoidCrowns = false;
        }

        double GuidedPitch(double clearance)
        {
            double horizon = Celestial.GlideHeight(Body);
            return -6 - 84 * FlightMath.LogEase(horizon, GuidanceLimit, clearance);
        }

        /// <summary>Rise or descend over the selected point. May be reversed in flight.</summary>
        public void Approach(double targetClearance, double durationSeconds) =>
            Approach(targetClearance, durationSeconds, false);

        // G and O request a nadir lock even when the original lens was oblique.
        // Scripted camera round trips may instead preserve the authored lens.
        internal void Approach(double targetClearance, double durationSeconds, bool lockNadir)
        {
            if (!FlightMath.Finite(targetClearance) || !FlightMath.Finite(durationSeconds)) return;
            avoidCrowns = false;
            crownLift = 0;
            flyToLens = false;
            if (lockNadir) authoredOrbitPitch = -90;
            finishHeight = Bound(targetClearance);
            finishPitch = finishHeight >= GuidanceLimit ? authoredOrbitPitch : GuidedPitch(finishHeight);
            duration = Math.Max(0, durationSeconds);
            BeginFocus(.3 * duration);
            if (centering) duration -= focusTime;
            acceleration = lockNadir && duration > 0 ?
                Math.Min(.34, (finishHeight > Clearance ? .63 : 1.08) / duration) : 0;
            StartVertical();
            IsTransit = true;
            wheel = Speed = 0;
            if (duration == 0) Navigate(0);
        }

        // Field flights begin at nadir. Reveal the horizon in the closing
        // seconds and arrive with the same lens used in the journal.
        internal void ApproachView(double height, double pitch, double seconds)
        {
            if (!FlightMath.Finite(pitch) || !FlightMath.Finite(seconds) || seconds <= 0 ||
                !FlightMath.Finite(height)) throw new ArgumentOutOfRangeException();
            Approach(height, seconds, true);
            finishPitch = FlightMath.Clamp(pitch, -90, 90);
            flyToLens = true;
        }

        void StartVertical()
        {
            elapsed = 0;
            startHeight = requestedHeight = Clearance;
            startPitch = Pitch;
            transitGround = Ground;
        }

        // Integrate a smoothstep velocity ramp on both ends of a uniform
        // log-height flight. Speed and acceleration reach zero at both stops.
        // Evaluate absolute time rather than integrating once per display frame.
        double FlightProgress(double t)
        {
            if (acceleration <= 0) return FlightMath.Ease(t);
            double edge = Math.Min(t, 1 - t);
            double travel = edge - acceleration * .5;
            if (edge < acceleration)
            {
                double x = edge / acceleration;
                travel = acceleration * x * x * x * (1 - .5 * x);
            }
            double progress = travel / (1 - acceleration);
            return t < .5 ? progress : 1 - progress;
        }

        void Navigate(double dt)
        {
            Speed = 0;
            if (centering)
            {
                double seconds = dt;
                double distance = Focus(ref dt, false);
                if (seconds > 0) Speed = distance / seconds;
                if (centering) return;
                StartVertical();
            }
            double remaining = duration - elapsed;
            elapsed += dt;
            bool done = elapsed >= duration * (1 - 1e-12);
            double u = done ? 1 : FlightProgress(elapsed / duration);
            requestedHeight = done ? finishHeight :
                startHeight * Math.Exp(Math.Log(finishHeight / startHeight) * u);
            // Decay small lens offsets before reaching the horizon transition.
            // A surface climb converges to true nadir by the orbit threshold.
            if (done) Pitch = finishPitch;
            else if (flyToLens)
            {
                double reveal = Math.Min(duration, Math.Max(4, Math.Abs(finishPitch - startPitch) * .088));
                Pitch = FlightMath.Mix(startPitch, finishPitch, FlightMath.Smooth(duration - reveal, duration, elapsed));
            }
            else if (authoredOrbitPitch == -90)
            {
                double remainingOffset = 1 - u;
                if (startHeight >= GuidanceLimit)
                    remainingOffset = 1 - FlightMath.Smooth(0, Math.Min(.85, duration), elapsed);
                else if (finishHeight >= GuidanceLimit)
                    remainingOffset = 1 - FlightMath.LogEase(startHeight, GuidanceLimit, requestedHeight);
                double offset = startPitch - GuidedPitch(startHeight);
                Pitch = FlightMath.Clamp(GuidedPitch(requestedHeight) + offset * remainingOffset, -90, 90);
            }
            else Pitch = FlightMath.Mix(startPitch, finishPitch, u);

            // A more detailed elevation tile can arrive mid-flight. Ease it into the
            // reference surface and converge to the sampled height by the final frame.
            Ground = Elevation(Latitude, Longitude, Ground);
            double blend = done ? 1 : Math.Max(1 - Math.Exp(-dt / TerrainLag), dt / remaining);
            transitGround = done ? Ground : FlightMath.Mix(transitGround, Ground, blend);
            Altitude = FlightMath.Clamp(transitGround + requestedHeight,
                Ground + Math.Min(ManualMinimum, requestedHeight), Ground + 40 * Radius);
            IsTransit = !done;
            if (flyToLens) freeLook = IsOrbit && Pitch > -88;
        }

        static double Input(double value, double limit)
        {
            return FlightMath.Finite(value) ? FlightMath.Clamp(value, -limit, limit) : 0;
        }

        /// <summary>
        /// Forward and strafe are tangent to the planet, even looking straight down.
        /// Lift changes height, positive wheel detents zoom in, and orbital drag moves
        /// the globe with the pointer. Call once per frame with elapsed seconds.
        /// </summary>
        public void Step(double dt, PilotInput pilot) => Step(dt, pilot, 61, 0);
        public void Step(double dt, PilotInput pilot, double fov) => Step(dt, pilot, fov, 0);

        public void Step(double dt, PilotInput pilot, double fov, double roll)
        {
            if (!FlightMath.Finite(dt) || dt < 0) return;
            double forward = Input(pilot.Forward, 1), strafe = Input(pilot.Strafe, 1), lift = Input(pilot.Lift, 1);
            double yaw = Input(pilot.Yaw, 180), pitch = Input(pilot.Pitch, 180), zoom = Input(pilot.Zoom, 14);
            double planar = Math.Sqrt(forward * forward + strafe * strafe);
            bool steering = planar > 0 || lift != 0 || yaw != 0 || pitch != 0 || pilot.PointerDrag;
            bool manual = steering || zoom != 0;
            Speed = 0;
            if (IsTransit && !manual && !pilot.Takeover) { Navigate(dt); return; }
            if (IsTransit || (pilot.Takeover && dt == 0))
            {
                // A detail page may have become resident since the last authored
                // frame. Transfer clearance, not a stale absolute eye altitude.
                requestedHeight = Clearance;
                Ground = Elevation(Latitude, Longitude, Ground);
                Altitude = Ground + requestedHeight;
                IsTransit = false;
            }
            if (manual) authoredOrbitPitch = -90;
            // Pointer motion and wheel detents can both signal a takeover. Only
            // a standalone stop, or a deliberate reversal, cancels wheel momentum.
            bool stop = pilot.Takeover && !manual;
            if (stop || zoom * wheel > 0 || lift * wheel < 0) wheel = 0;
            if (stop || steering) centering = false;
            D3 anchor = default;
            bool grabbing = false;
            double lens = 0;
            if (pilot.PointerDrag && IsOrbit)
            {
                lens = Math.Tan(.5 * Rad * (FlightMath.Finite(fov) ? FlightMath.Clamp(fov, 1, 179) : 61));
                roll = Input(roll, 360);
                grabbing = StartGrab(pilot, lens, roll, out anchor);
            }
            else if (pilot.OrbitDrag && IsOrbit)
            {
                // The gamepad supplies angular impulses, without a cursor.
                double length = Math.Sqrt(yaw * yaw + pitch * pitch);
                if (length > 0)
                {
                    double angle = length * Rad * Math.Min(1.5, Clearance / Radius);
                    Advance(-pitch / length, -yaw / length, angle);
                    if (dt > 0) Speed = Radius * angle / dt;
                }
            }
            else
            {
                if (yaw != 0) SetHeading(Heading + yaw);
                Pitch = FlightMath.Clamp(Pitch + pitch, -90, 90);
                if (pitch != 0 || yaw != 0) freeLook = IsOrbit && Pitch > -90;
            }

            if (zoom != 0 || lift != 0)
            {
                requestedHeight = Math.Max(ManualMinimum, Clearance);
                Altitude = Ground + requestedHeight;
                if (zoom != 0 && !centering && planar == 0 && lift == 0) BeginFocus(1.2);
            }
            if (Body==0 && TreeCover!=null && (zoom!=0 || lift!=0 || planar>0)) avoidCrowns=true;
            wheel = FlightMath.Clamp(wheel - .38 * zoom, -18, 18);
            if (centering)
            {
                double seconds = dt;
                double distance = Focus(ref dt, true);
                if (seconds > 0) Speed = distance / seconds;
                if (centering || dt <= 0) return;
            }
            double norm = Math.Max(1, Math.Sqrt(planar * planar + lift * lift));
            double along = planar > 0 ? forward / planar : 0;
            double across = planar > 0 ? strafe / planar : 0;
            // Consume pointer impulses once. Subdivide held controls for terrain contact
            // and average the actual arc lengths, excluding all vertical motion.
            int steps = planar > 0 ? Math.Max(1, (int)Math.Ceiling(Math.Min(dt, 2) * 60)) : 1;
            for (int i = 0; i < steps; ++i)
            {
                double seconds = dt / steps;
                double before = requestedHeight;
                bool rising = wheel > 0 || lift > 0;
                Elevate(seconds, lift / norm, pilot.Boost);
                double rate = TravelRate(before, requestedHeight) * (pilot.Boost ? 3 : 1);
                double speed = rate * planar / norm;
                if (seconds > 0 && speed > 0)
                {
                    Advance(along, across, speed / Radius * seconds);
                    Speed += speed / steps;
                }
                Follow(seconds, along, across, speed, rising);
            }
            if (grabbing)
            {
                double distance = FinishGrab(pilot, lens, roll, anchor);
                if (dt > 0) Speed += distance / dt;
            }
            if (!IsOrbit) freeLook = false;
        }

        // Held lift is exponential. The logarithmic mean integrates its speed over
        // the interval, so climbing diagonally travels equally far at 30 and 120 Hz.
        double TravelRate(double before, double after)
        {
            const double baseRate = 4, gain = .78;
            double limit = .30 * Radius;
            double low = Math.Min(before, after), high = Math.Max(before, after);
            double cap = (limit - baseRate) / gain;
            if (low >= cap) return limit;
            if (high - low < low * 1e-5) return Math.Min(limit, baseRate + gain * (low + high) * .5);
            // Split an interval which reaches orbital speed part-way through.
            double area = high <= cap ? high - low : cap - low + cap * Math.Log(high / cap);
            return baseRate + gain * area / Math.Log(high / low);
        }

        void Elevate(double dt, double lift, bool boost)
        {
            if (dt == 0 || (lift == 0 && wheel == 0)) return;
            double zoom = wheel * (1 - Math.Exp(-10 * dt));
            wheel -= zoom;
            if (Math.Abs(wheel) < 1e-10) { zoom += wheel; wheel = 0; }
            double step = lift * (boost ? 3.6 : 1.25) * dt;
            double floor = centering ? Math.Min(GuidanceLimit, requestedHeight) : ManualMinimum;
            double lifted = Math.Max(floor, Bound(requestedHeight * Math.Exp(FlightMath.Clamp(step, -20, 20))));
            double next = Math.Max(floor, Bound(lifted * Math.Exp(zoom)));
            if (centering && next == floor && zoom < 0) wheel += zoom - Math.Log(next / lifted);
            else if ((next == floor && wheel < 0) || (next == 40 * Radius && wheel > 0)) wheel = 0;
            if (zoom != 0 && !centering && !freeLook)
            {
                // Preserve a local look offset for small corrections. Fade it out
                // smoothly when climbing so an orbital zoom never points into space.
                double offset = Pitch - GuidedPitch(lifted);
                if (next >= GuidanceLimit || lifted >= GuidanceLimit) offset = 0;
                else if (next > lifted && next > 1500)
                    offset *= (1 - FlightMath.LogEase(Celestial.Star(Body)?1500000:1500, GuidanceLimit, next)) /
                              Math.Max(1e-12, 1 - FlightMath.LogEase(Celestial.Star(Body)?1500000:1500, GuidanceLimit, lifted));
                Pitch = FlightMath.Clamp(GuidedPitch(next) + offset, -90, 90);
            }
            Altitude += next - requestedHeight;
            requestedHeight = next;
        }

        D3 Track(double along, double across)
        {
            return along * facing + across * Cross(Radial, facing);
        }

        // Rotate the position and parallel-transport its heading by the same arc.
        // A held diagonal stick therefore traces one great circle through either pole.
        void Advance(double along, double across, double angle)
        {
            D3 previous = Radial, track = Track(along, across);
            double c = Math.Cos(angle), s = Math.Sin(angle);
            CarriedFrame(c * previous + s * track, facing + along * ((c - 1) * track - s * previous));
        }

        void Follow(double dt, double along, double across, double speed, bool rising)
        {
            double previous = Ground;
            Ground = Elevation(Latitude, Longitude, previous);
            if (RefiningTerrain && speed == 0 && !rising && dt > 0 && requestedHeight < 500)
            {
                // Carry a low, stationary observer with a smoothly resolving
                // survey. Keep the normal lag for discontinuities, travelling
                // cameras, and an explicit climb. Never alter a wheel command.
                double dy = Ground - previous;
                if (Math.Abs(dy) <= 1850 * dt)
                    Altitude += dy * (1 - FlightMath.Smooth(140, 500, requestedHeight));
            }
            if (avoidCrowns && TreeCover!=null)
            {
                // Anticipate entry with a spatial collar. Ease newly streamed
                // habitat pages over time, and never subtract from an ascent.
                if (requestedHeight < 130)
                {
                    double cover = TreeCover(this);
                    double lift = FlightMath.Finite(cover) ? 14 * FlightMath.Unit(cover) : 0;
                    double blend = Clearance>=32 ? 1 : 1 - Math.Exp(-dt / .125);
                    crownLift += (lift - crownLift) * blend;
                    if (Math.Abs(crownLift-lift) < .001) crownLift = lift;
                    if (requestedHeight < ManualMinimum && (requestedHeight>=18 || crownLift>.001))
                    {
                        requestedHeight = ManualMinimum;
                        if (wheel<0) wheel=0;
                    }
                }
                else crownLift=0;
            }
            if (rising && requestedHeight < 10000)
            {
                // Neither an uphill shelf nor a newly resolved lower tile should
                // cancel an explicit climb away from the surface.
                Altitude = Math.Max(Altitude, Ground + requestedHeight);
                requestedHeight = Clearance;
            }
            // Hold terrain clearance near the surface and datum altitude in orbit.
            // Blend how much of each elevation change the commanded height absorbs.
            double free = FlightMath.LogEase(500, 10000, requestedHeight);
            if (free < 1)
            {
                if (!rising && free > 0 && previous != Ground)
                {
                    // Midpoint integration keeps repeated equal hills and valleys
                    // from ratcheting the clearance lower through the blend zone.
                    double delta = previous - Ground;
                    double mid = requestedHeight + .5 * delta * free;
                    requestedHeight = Bound(requestedHeight + delta * FlightMath.LogEase(500, 10000, mid));
                }
                double lead = 0;
                if (speed > 0 && dt > 0 && requestedHeight < 1200)
                {
                    double a = speed / Radius * TerrainLag;
                    D3 ahead = Math.Cos(a) * Radial + Math.Sin(a) * Track(along, across);
                    Coordinates(ahead, out double lat, out double lon);
                    lead = Math.Max(0, Elevation(lat, lon, Ground) - Ground) *
                        (1 - FlightMath.Smooth(500, 1200, requestedHeight));
                }
                double error = Ground + requestedHeight + lead - Altitude;
                double descent = 6 + 1.5 * Math.Max(0, Clearance) + .18 * speed;
                Altitude += Math.Max(-descent * dt, error * (1 - Math.Exp(-dt / TerrainLag)));
            }
            Altitude = FlightMath.Clamp(Altitude, Ground + Math.Min(ManualMinimum, requestedHeight), Ground + 40 * Radius);
            if (free == 1) requestedHeight = Clearance;
        }
    }
}
