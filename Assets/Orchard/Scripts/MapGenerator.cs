using System.Collections.Generic;
using UnityEngine;

namespace Orchard
{
    // ai technique: procedural generation + validation
    // hills (~10%), 8 bushes and the 6 trees are placed once and stay the whole game.
    // a breadth-first flood fill from the farmer's start checks that
    //   - every tree can be reached, and
    //   - every side of the board has at least 3 open edge cells joined to the orchard,
    //     so enemies can always come in from all four sides and never spawn in a sealed pocket, and
    //   - every tree has at least 4 open cells around it (never boxed in by hills);
    // otherwise the layout is thrown away. the reachable area is kept and used to pick spawn points.
    // each night only the mud puddles and fallen branches are regenerated (from the rain).
    public static class MapGenerator
    {
        static bool Clear(int cx, int cy, int scx, int scy)
        {
            return System.Math.Abs(cx - scx) <= 1 && System.Math.Abs(cy - scy) <= 1;
        }

        public static void BuildStatic(OrchardGame g)
        {
            int N = C.GW * C.GH;
            int tries = 0;
            while (true)
            {
                tries++;
                g.grid = new int[C.GW, C.GH]; // all GRASS (0)
                int scx = C.GW >> 1, scy = C.GH >> 1;

                int hillCount = (int)System.Math.Floor(N * 0.10);
                if (tries > 40) hillCount = (int)System.Math.Floor(hillCount * 0.8);
                int placed = 0, gg = 0;
                while (placed < hillCount && gg < 4000)
                {
                    gg++;
                    int cx = 1 + (int)(U.R() * (C.GW - 2));
                    int cy = 1 + (int)(U.R() * (C.GH - 2));
                    if (Clear(cx, cy, scx, scy) || g.grid[cx, cy] != C.GRASS) continue;
                    g.grid[cx, cy] = C.HILL;
                    placed++;
                }

                for (int i = 0; i < 8; i++)
                {
                    int cx = 1 + (int)(U.R() * (C.GW - 2));
                    int cy = 1 + (int)(U.R() * (C.GH - 2));
                    if (!Clear(cx, cy, scx, scy) && g.grid[cx, cy] == C.GRASS) g.grid[cx, cy] = C.BUSH;
                }

                List<Cell> tc = new List<Cell>();
                gg = 0;
                while (tc.Count < 6 && gg < 1500)
                {
                    gg++;
                    int cx = 1 + (int)(U.R() * (C.GW - 2));
                    int cy = 1 + (int)(U.R() * (C.GH - 2));
                    if (g.grid[cx, cy] != C.GRASS) continue;
                    if (System.Math.Abs(cx - scx) <= 1 && System.Math.Abs(cy - scy) <= 1) continue;
                    bool cl = false;
                    for (int i = 0; i < tc.Count; i++)
                    {
                        if (System.Math.Abs(tc[i].cx - cx) + System.Math.Abs(tc[i].cy - cy) < 3) { cl = true; break; }
                    }
                    if (cl) continue;
                    tc.Add(new Cell(cx, cy));
                }
                if (tc.Count < 6)
                {
                    if (tries > 200) break;
                    continue;
                }
                for (int i = 0; i < tc.Count; i++) g.grid[tc[i].cx, tc[i].cy] = C.GRASS;

                if (!ReachableStatic(g, new Cell(scx, scy), tc) || !EdgesOpen(g) || !TreesOpen(g, tc))
                {
                    if (tries > 200) break;
                    continue;
                }

                Finish(g, tc, tries);
                return;
            }

            // safety net (practically never reached): keep the last layout so the game can run
            List<Cell> fallback = new List<Cell>();
            for (int x = 1; x < C.GW - 1 && fallback.Count < 6; x += 2)
                fallback.Add(new Cell(x, 2));
            for (int i = 0; i < fallback.Count; i++) g.grid[fallback[i].cx, fallback[i].cy] = C.GRASS;
            Finish(g, fallback, tries);
        }

        static void Finish(OrchardGame g, List<Cell> tc, int tries)
        {
            g.baseGrid = (int[,])g.grid.Clone(); // snapshot hills+bushes+grass (no mud)
            g.treeCells = tc;
            g.trees = new List<TreeEntity>();
            for (int i = 0; i < tc.Count; i++) g.trees.Add(new TreeEntity(tc[i].cx, tc[i].cy));
            g.staticBuilt = true;
            g.LogEvent("Map built: hills & trees set (" + tries + " tries)");
        }

        // every tree needs at least 4 open cells around it (of 8), so it is never boxed in by hills:
        // enemies can surround it and pip can always get next to it
        static bool TreesOpen(OrchardGame g, List<Cell> tc)
        {
            foreach (Cell t in tc)
            {
                int open = 0;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int x = t.cx + dx, y = t.cy + dy;
                        if (U.inB(x, y) && g.grid[x, y] == C.GRASS && g.reach[x, y]) open++;
                    }
                if (open < 4) return false;
            }
            return true;
        }

        // every side needs at least 3 edge cells inside the reachable area
        static bool EdgesOpen(OrchardGame g)
        {
            int left = 0, right = 0, top = 0, bottom = 0;
            for (int i = 0; i < C.GH; i++)
            {
                if (g.reach[0, i]) left++;
                if (g.reach[C.GW - 1, i]) right++;
            }
            for (int i = 0; i < C.GW; i++)
            {
                if (g.reach[i, 0]) top++;
                if (g.reach[i, C.GH - 1]) bottom++;
            }
            return left >= 3 && right >= 3 && top >= 3 && bottom >= 3;
        }

        // validation: flood fill over grass only (hills/bushes block); mud is added later and only helps
        public static bool ReachableStatic(OrchardGame g, Cell start, List<Cell> tc)
        {
            bool[,] seen = new bool[C.GW, C.GH];
            Queue<Cell> q = new Queue<Cell>();
            q.Enqueue(start);
            seen[start.cx, start.cy] = true;
            int[] ndx = { 1, -1, 0, 0 };
            int[] ndy = { 0, 0, 1, -1 };
            while (q.Count > 0)
            {
                Cell c = q.Dequeue();
                for (int k = 0; k < 4; k++)
                {
                    int nx = c.cx + ndx[k], ny = c.cy + ndy[k];
                    if (!(U.inB(nx, ny) && g.grid[nx, ny] == C.GRASS) || seen[nx, ny]) continue;
                    seen[nx, ny] = true;
                    q.Enqueue(new Cell(nx, ny));
                }
            }
            g.reach = seen;
            for (int i = 0; i < tc.Count; i++)
                if (!seen[tc[i].cx, tc[i].cy]) return false;
            return true;
        }

        // only the mud puddles + fallen branches change each night (from the rain)
        public static void NewNightTerrain(OrchardGame g)
        {
            g.grid = (int[,])g.baseGrid.Clone();
            int scx = C.GW >> 1, scy = C.GH >> 1;
            int mudTarget = (int)System.Math.Floor(C.GW * C.GH * 0.10);
            int mud = 0, gg = 0;
            while (mud < mudTarget && gg < 5000)
            {
                gg++;
                int bx = 1 + (int)(U.R() * (C.GW - 2));
                int by = 1 + (int)(U.R() * (C.GH - 2));
                for (int k = 0; k < 4; k++)
                {
                    int cx = bx + (int)(U.R() * 3 - 1);
                    int cy = by + (int)(U.R() * 3 - 1);
                    if (U.inB(cx, cy) && g.grid[cx, cy] == C.GRASS && !Clear(cx, cy, scx, scy))
                    {
                        g.grid[cx, cy] = C.MUD;
                        mud++;
                        if (mud >= mudTarget) break;
                    }
                }
            }
            for (int i = 0; i < g.treeCells.Count; i++) g.grid[g.treeCells[i].cx, g.treeCells[i].cy] = C.GRASS; // trees never sit on mud

            g.branches = new List<Branch>();
            for (int i = 0; i < 18; i++)
            {
                int cx = (int)(U.R() * C.GW), cy = (int)(U.R() * C.GH);
                if (g.grid[cx, cy] == C.GRASS)
                {
                    Pos c = U.cc(cx, cy);
                    Branch b = new Branch();
                    b.x = c.x + (U.R() - .5) * 30;
                    b.y = c.y + (U.R() - .5) * 30;
                    b.a = U.R() * 6.28;
                    g.branches.Add(b);
                }
            }

            g.tufts = new List<Tuft>();
            for (int i = 0; i < 105; i++)
            {
                int cx = (int)(U.R() * C.GW), cy = (int)(U.R() * C.GH);
                if (g.grid[cx, cy] == C.GRASS)
                {
                    Pos c = U.cc(cx, cy);
                    Tuft t = new Tuft();
                    t.x = c.x + (U.R() - .5) * 26;
                    t.y = c.y + (U.R() - .5) * 26;
                    g.tufts.Add(t);
                }
            }
        }
    }
}
