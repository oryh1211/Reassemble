using UnityEngine;

// Repaint only. All positions and signals come from the current frame, including workshop maps.
internal sealed partial class LinkUI
{
    private readonly SignalView[] views = { new SignalView(), new SignalView() };

    internal void DrawSignals(LinkDemoLevel2D level, LinkSplitCamera2D rig, LinkBody2D body, bool showMapSignals)
    {
        if (Event.current.type != EventType.Repaint || !level || level.IsPrologue || level.Complete) return;
        if (level.UsesPrefabMap && !showMapSignals) return;
        Camera first = rig.ForOwner(0, body.Form);
        Camera second = rig.ForOwner(1, body.Form);
        views[0].Draw(first, level, body);
        if (second != first && body.IsSplit)
            views[1].Draw(second, level, body);
    }

    private sealed class SignalView
    {
        private Camera cam;
        private float unit;
        private LinkDemoLevel2D stage;
        private LinkBody2D bodies;

        internal void Draw(Camera camera, LinkDemoLevel2D level, LinkBody2D body)
        {
            if (!camera || camera.pixelHeight < 32) return;
            cam = camera;
            stage = level;
            bodies = body;
            Rect area = cam.pixelRect;
            area.y = Screen.height - area.yMax;
            unit = area.height / (2 * cam.orthographicSize);
            Color old = GUI.color;
            GUI.BeginGroup(area);
            try
            {
                if (stage.UsesPrefabMap) Map();
                else Tutorial();
            }
            finally { GUI.EndGroup(); GUI.color = old; }
        }

        private Vector2 ScreenPoint(Vector2 world)
        {
            Vector3 v = cam.WorldToViewportPoint(world);
            return new Vector2(v.x * cam.pixelWidth, (1-v.y) * cam.pixelHeight);
        }

        private static void Block(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }

        private static void Track(Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 border = Vector2.one * width;
            Block(new Rect(Vector2.Min(a,b) - border * .5f, Vector2.Max(a,b) - Vector2.Min(a,b) + border), color);
        }

        private void Node(Vector2 p, bool on, LinkStylePlate plate)
        {
            float r = Mathf.Clamp(unit * .066f, 3.5f, 6f);
            Block(new Rect(p.x-r, p.y-r, 2*r, 2*r), plate.Ink);
            r *= .56f;
            Block(new Rect(p.x-r, p.y-r, 2*r, 2*r), on ? plate.MechanismLive : plate.Paper);
        }

        private void Wire(Vector2 from, Vector2 to, bool on, float margin = .64f)
        {
            Vector2 a = ScreenPoint(from), b = ScreenPoint(to);
            float dx = b.x-a.x;
            if (Mathf.Abs(dx) > unit*(margin+.25f))
            {
                a.x += Mathf.Sign(dx)*unit*margin;
                b.x -= Mathf.Sign(dx)*unit*.2f;
            }
            else if (Mathf.Abs(b.y-a.y)>unit*margin)
                a.y += Mathf.Sign(b.y-a.y)*unit*margin;
            Vector2 bend = new Vector2(Mathf.Lerp(a.x,b.x,.54f),a.y);
            Vector2 end = new Vector2(bend.x,b.y);
            float step = Mathf.Max(12,unit*.34f);
            float offset = on ? Mathf.Repeat(Time.time * 1.85f,1) * step : 0;
            LinkStylePlate plate = LinkStylePlate.Current ?? LinkStylePlate.Print;
            float trackW = Mathf.Clamp(unit * .022f, 1.2f, 2.2f);
            Color track = LinkPalette.WithAlpha(plate.Ink, on ? .82f : .36f);
            if (a.y == b.y || a.x == b.x)
            {
                Track(a,b,trackW,track);
                Segment(a,b,on,step,ref offset);
            }
            else
            {
                Track(a,bend,trackW,track);
                Track(bend,end,trackW,track);
                Track(end,b,trackW,track);
                Segment(a,bend,on,step,ref offset);
                Segment(bend,end,on,step,ref offset);
                Segment(end,b,on,step,ref offset);
                Node(bend,on,plate);
                Node(end,on,plate);
            }
            Node(a,on,plate);
            Node(b,on,plate);
        }

        private void Segment(Vector2 a, Vector2 b, bool on, float step, ref float offset)
        {
            float length = Vector2.Distance(a,b);
            if (length < .01f) return;
            Vector2 dir = (b-a)/length;
            float w = on ? Mathf.Clamp(unit*.054f,2.4f,5f) : Mathf.Clamp(unit*.042f,1.6f,4f);
            LinkStylePlate plate = LinkStylePlate.Current ?? LinkStylePlate.Print;
            Color color = on ? plate.MechanismLive : LinkPalette.WithAlpha(plate.Paper, .86f);
            Color outline = LinkPalette.WithAlpha(plate.Ink, on ? 1f : .85f);
            for (float i=offset-step; i<length; i+=step)
            {
                float start = Mathf.Max(0,i), stop = Mathf.Min(length,i+step*.55f);
                if (stop <= start) continue;
                Vector2 p = a + dir*((start+stop)*.5f);
                if (p.x < -step || p.x > cam.pixelWidth+step || p.y < -step || p.y > cam.pixelHeight+step) continue;
                Vector2 size = dir.x == 0 ? new Vector2(w,stop-start) : new Vector2(stop-start,w);
                Rect r = new Rect(p-size*.5f,size);
                Block(new Rect(r.x-1,r.y-1,r.width+2,r.height+2),outline);
                Block(r,color);
                if (on)
                {
                    Vector2 core = dir.x == 0 ? new Vector2(1f, size.y*.75f) : new Vector2(size.x*.75f, 1f);
                    Block(new Rect(p-core*.5f,core),plate.Paper);
                }
            }
            offset = Mathf.Repeat(offset-length,step);
        }

        private void Map()
        {
            if (!stage.Map || stage.Map.items == null) return;
            foreach (var dest in stage.Map.items)
            {
                if (!dest || !dest.isActiveAndEnabled || (dest.kind == LinkPiece.Gate && dest.active && dest.latch)) continue;
                if (dest.inputs == null) continue;
                foreach (var src in dest.inputs)
                    if (src && src.isActiveAndEnabled) Wire(src.Pos,dest.Pos,src.active,
                        src.face ? src.face.bounds.extents.x + .09f : .6f);
            }
        }

        private void Tutorial()
        {
            var spec = stage.Current.Tutorial;
            if (spec == null || stage.GateOpen) return;
            Vector2 door = new Vector2(spec.GateX,stage.Target.y);
            Wire(stage.Target,door,stage.Hit,spec.SwitchMode == LinkSwitchMode.Spring ? .84f : .62f);
            if (!spec.HasPads) return;
            for (int i=0;i<2;i++)
            {
                Vector2 pos = new Vector2(stage.PadX(i),.055f);
                bool seated = stage.Hit && bodies.Form == stage.Required && bodies.IsGrounded(i)
                    && Mathf.Abs(bodies.Body(i).position.x + bodies.LateralOffset(i)-pos.x) <= .75f;
                Wire(pos,new Vector2(door.x,.4f+i*.25f),seated,.8f);
            }
        }
    }
}


