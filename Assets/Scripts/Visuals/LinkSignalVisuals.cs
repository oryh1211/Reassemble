using UnityEngine;

// Repaint only. All positions and signals come from the current frame, including workshop maps.
internal sealed partial class LinkUI
{
    private static readonly Color Ink = new Color32(15,15,21,255);
    private static readonly Color Live = new Color32(30,201,131,255);
    private static readonly Color Amber = new Color32(255,176,42,255);
    private GUIStyle keyStyle;
    private readonly SignalView[] views = { new SignalView(), new SignalView() };

    internal void DrawSignals(LinkDemoLevel2D level, LinkSplitCamera2D rig, LinkBody2D body,
        LinkTethers2D parts, LinkPart selected)
    {
        if (Event.current.type != EventType.Repaint || !level || level.IsPrologue || level.Complete) return;
        InitLettering();
        keyStyle ??= new GUIStyle(label) { fontStyle = FontStyle.Bold };
        keyStyle.font = label.font;
        Camera first = rig.ForOwner(0, body.Form);
        Camera second = rig.ForOwner(1, body.Form);
        views[0].Draw(first, level, body, parts, selected, keyStyle);
        if (second != first && body.IsSplit)
            views[1].Draw(second, level, body, parts, selected, keyStyle);
        keyStyle.font = null;
    }

    private sealed class SignalView
    {
        private Camera cam;
        private float unit, pulse, best, shown;
        private Vector2 focus, keyAt;
        private string key, previous;
        private LinkDemoLevel2D stage;
        private LinkBody2D bodies;
        private LinkTethers2D tethers;
        private LinkPart part;

        internal void Draw(Camera camera, LinkDemoLevel2D level, LinkBody2D body,
            LinkTethers2D parts, LinkPart selected, GUIStyle style)
        {
            if (!camera || camera.pixelHeight < 32) return;
            cam = camera;
            stage = level;
            bodies = body;
            tethers = parts;
            part = selected;
            Rect area = cam.pixelRect;
            area.y = Screen.height - area.yMax;
            unit = area.height / (2 * cam.orthographicSize);
            pulse = .5f + .5f * Mathf.Sin(Time.time * 3.6f);
            best = 36;
            key = null;
            focus = body.Body(parts.Owner(selected)).position;
            Color old = GUI.color;
            GUI.BeginGroup(area);
            try
            {
                if (stage.UsesPrefabMap) Map();
                else Tutorial();
                if (previous != key) { shown = Time.time; previous = key; }
                if (key != null) Badge(style, area.size);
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

        // A short ink shadow keeps the dashes readable against both sky and terrain.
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
            float offset = on ? Mathf.Repeat(Time.time * 1.65f,1) * step : 0;
            if (a.y == b.y) { Segment(a,b,on,step,ref offset); return; }
            Segment(a,bend,on,step,ref offset);
            Segment(bend,end,on,step,ref offset);
            Segment(end,b,on,step,ref offset);
        }

        private void Segment(Vector2 a, Vector2 b, bool on, float step, ref float offset)
        {
            float length = Vector2.Distance(a,b);
            if (length < .01f) return;
            Vector2 dir = (b-a)/length;
            float w = Mathf.Clamp(unit*.042f,1.6f,4);
            Color color = on ? Live : new Color(1,.96f,.82f,.78f);
            for (float i=offset-step; i<length; i+=step)
            {
                float start = Mathf.Max(0,i), stop = Mathf.Min(length,i+step*.55f);
                if (stop <= start) continue;
                Vector2 p = a + dir*((start+stop)*.5f);
                if (p.x < -step || p.x > cam.pixelWidth+step || p.y < -step || p.y > cam.pixelHeight+step) continue;
                Vector2 size = dir.x == 0 ? new Vector2(w,stop-start) : new Vector2(stop-start,w);
                Rect r = new Rect(p-size*.5f,size);
                Block(new Rect(r.x-1,r.y-1,r.width+2,r.height+2),new Color(.06f,.06f,.09f,.72f));
                Block(r,color);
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
            foreach (var item in stage.Map.items)
            {
                if (!item || !item.isActiveAndEnabled || item.active || !item.Powered) continue;
                switch (item.kind)
                {
                    case LinkPiece.SplitPad:
                        Pad(item.Pos,item.form,item.owner);
                        break;
                    case LinkPiece.PressurePlate:
                        if (item.accepts == LinkWeight.Body) Mark(item.Pos,"踩住",.23f);
                        else ThrowMark(item.Pos,item,.23f);
                        break;
                    case LinkPiece.Square: case LinkPiece.Diamond: case LinkPiece.Hexagon:
                    case LinkPiece.Circle: case LinkPiece.Triangle:
                        if (item.device?.Attached != true) ThrowMark(item.Pos,item,.78f);
                        break;
                }
            }
        }

        private void Tutorial()
        {
            var spec = stage.Current.Tutorial;
            if (spec == null || stage.GateOpen) return;
            Vector2 door = new Vector2(spec.GateX,stage.Target.y);
            Wire(stage.Target,door,stage.Hit,spec.SwitchMode == LinkSwitchMode.Spring ? .84f : .62f);
            if (!stage.Hit) ThrowMark(stage.Target,null,.78f);
            if (!spec.HasPads) return;
            for (int i=0;i<2;i++)
            {
                Vector2 pos = new Vector2(stage.PadX(i),.055f);
                bool seated = stage.Hit && bodies.Form == stage.Required && bodies.IsGrounded(i)
                    && Mathf.Abs(bodies.Body(i).position.x + bodies.LateralOffset(i)-pos.x) <= .75f;
                Wire(pos,new Vector2(door.x,.4f+i*.25f),seated,.8f);
                if (stage.Hit && !seated) Pad(pos,stage.Required,i);
            }
        }

        private void Pad(Vector2 pos, LinkForm form, int owner)
        {
            string hint = null;
            if (bodies.Form == form) hint = owner == 0 ? "A / D" : "← / →";
            else if (!bodies.IsSplit && tethers.HeadSeated)
            {
                if (form == LinkForm.Waist && stage.Penalty != LinkRestriction.NoWaist) hint = "E";
                if (form == LinkForm.Vertical && stage.Penalty != LinkRestriction.NoSide) hint = "Q";
            }
            Mark(pos,hint,.22f);
        }

        private void ThrowMark(Vector2 pos, LinkMapItem item, float radius)
        {
            string hint = null;
            for (int n=-1;n<LinkTethers2D.Count;n++)
            {
                LinkPart choice = n<0 ? part : (LinkPart)n;
                if (stage.Blocked(choice) || tethers.IsOut(choice) ||
                    !(item ? item.Accept(choice) : stage.Accepts(choice))) continue;
                hint = n<0 ? "左键" : Keys[n];
                break;
            }
            Mark(pos,hint,radius);
        }
        private static readonly string[] Keys = { "1  左键","2  左键","3  左键","4  左键","5  左键" };

        private void Mark(Vector2 pos, string hint, float radius)
        {
            Vector2 p = ScreenPoint(pos);
            if (p.x<0 || p.x>cam.pixelWidth || p.y<0 || p.y>cam.pixelHeight) return;
            float gap = (radius+.07f+.09f*pulse)*unit;
            float w = Mathf.Max(2,unit*.064f);
            float half = radius < .4f ? unit*.65f : gap*.83f;
            for (int i=0;i<4;i++)
            {
                float x = p.x + (i%2==0 ? -half : half);
                float y = p.y + (i<2 ? -1 : 1)*gap*.87f;
                if (radius<.4f && i>=2) break;
                float h = w*(2.3f+1.5f*pulse);
                Matrix4x4 saved = GUI.matrix;
                float angle = (i==0 || i==3) ? -40 : 40;
                GUIUtility.RotateAroundPivot(angle,new Vector2(x,y));
                Block(new Rect(x-w*.5f-1,y-h*.5f-1,w+2,h+2),Ink);
                Block(new Rect(x-w*.5f,y-h*.5f,w,h),Color.Lerp(Amber,LinkUIStyle.PaperWhite,pulse));
                GUI.matrix = saved;
            }
            float d = (pos-focus).sqrMagnitude;
            if (bodies.IsSplit) d = Mathf.Min(d,(pos-bodies.Body(1-tethers.Owner(part)).position).sqrMagnitude);
            if (hint == null || d>=best) return;
            best = d;
            key = hint;
            keyAt = p - Vector2.up*gap;
        }

        private void Badge(GUIStyle style, Vector2 size)
        {
            float rise = Mathf.SmoothStep(0,1,(Time.time-shown)*6);
            float s = Mathf.Clamp(unit/65f,.72f,1.55f)*(.84f+.16f*rise);
            style.fontSize = Mathf.RoundToInt(18*s);
            Vector2 box = new Vector2((key.Length>3 ? 88 : 60)*s,32*s);
            if (size.x<box.x+8 || size.y<box.y+8) return;
            Vector2 at = keyAt - Vector2.up*((20+rise*8)*s);
            at.x = Mathf.Clamp(at.x,box.x/2+4,size.x-box.x/2-4);
            at.y = Mathf.Clamp(at.y,box.y/2+4,size.y-box.y/2-4);
            Matrix4x4 saved = GUI.matrix;
            GUIUtility.RotateAroundPivot(-4,at);
            Rect r = new Rect(at-box*.5f,box);
            Block(new Rect(r.x-3,r.y-3,r.width+8,r.height+9),Ink);
            Block(r,LinkUIStyle.PaperWhite);
            Block(new Rect(r.x,r.y,5*s,r.height),Amber);
            GUI.color = Ink;
            GUI.Label(r,key,style);
            GUI.matrix = saved;
        }
    }
}


