using System;
using System.Collections.Generic;
using System.Text;

namespace MM
{
    /// <summary>
    /// Codificador QR mínimo (modo byte, corrección M, versiones 1–10), siguiendo la implementación de referencia de
    /// Project Nayuki (QR Code generator library, MIT). Suficiente para la URL de descarga de la foto.
    /// Devuelve la matriz de módulos [y, x] (true = oscuro), sin la zona de silencio.
    /// </summary>
    public static class QrEncoder
    {
        // tablas para corrección M, índice = versión (0 sin uso)
        static readonly int[] EccPerBlock = { -1, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26 };
        static readonly int[] NumBlocks = { -1, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5 };
        const int FormatEcl = 0;   // bits de formato del nivel M

        public static bool[,] Encode(string text)
        {
            byte[] data = Encoding.UTF8.GetBytes(text);
            int ver = 1;
            for (; ver <= 10; ver++)
            {
                int cap = NumDataCodewords(ver) * 8;
                int need = 4 + (ver <= 9 ? 8 : 16) + data.Length * 8;
                if (need <= cap) break;
            }
            if (ver > 10) throw new ArgumentException("texto demasiado largo para el QR");

            // bits de datos: modo byte (0100), longitud, bytes, terminador y relleno
            var bits = new List<bool>();
            void Append(int val, int len) { for (int i = len - 1; i >= 0; i--) bits.Add(((val >> i) & 1) != 0); }
            Append(4, 4);
            Append(data.Length, ver <= 9 ? 8 : 16);
            foreach (var b in data) Append(b, 8);
            int capBits = NumDataCodewords(ver) * 8;
            Append(0, Math.Min(4, capBits - bits.Count));
            Append(0, (8 - bits.Count % 8) % 8);
            for (int pad = 0xEC; bits.Count < capBits; pad ^= 0xEC ^ 0x11) Append(pad, 8);
            var codewords = new byte[bits.Count / 8];
            for (int i = 0; i < bits.Count; i++) if (bits[i]) codewords[i >> 3] |= (byte)(1 << (7 - (i & 7)));

            int size = ver * 4 + 17;
            var m = new bool[size, size];
            var fn = new bool[size, size];
            DrawFunctionPatterns(ver, size, m, fn);
            DrawCodewords(AddEccAndInterleave(codewords, ver), size, m, fn);

            int best = 0, bestPen = int.MaxValue;
            for (int k = 0; k < 8; k++)
            {
                ApplyMask(k, size, m, fn);
                DrawFormatBits(k, size, m, fn);
                int pen = Penalty(size, m);
                if (pen < bestPen) { bestPen = pen; best = k; }
                ApplyMask(k, size, m, fn);   // deshacer (XOR)
            }
            ApplyMask(best, size, m, fn);
            DrawFormatBits(best, size, m, fn);
            return m;
        }

        static int NumRawDataModules(int ver)
        {
            int r = (16 * ver + 128) * ver + 64;
            if (ver >= 2)
            {
                int na = ver / 7 + 2;
                r -= (25 * na - 10) * na - 55;
                if (ver >= 7) r -= 36;
            }
            return r;
        }

        static int NumDataCodewords(int ver) => NumRawDataModules(ver) / 8 - EccPerBlock[ver] * NumBlocks[ver];

        static void Set(bool[,] m, bool[,] fn, int x, int y, bool dark) { m[y, x] = dark; fn[y, x] = true; }

        static void DrawFunctionPatterns(int ver, int size, bool[,] m, bool[,] fn)
        {
            for (int i = 0; i < size; i++) { Set(m, fn, 6, i, i % 2 == 0); Set(m, fn, i, 6, i % 2 == 0); }
            DrawFinder(3, 3, size, m, fn); DrawFinder(size - 4, 3, size, m, fn); DrawFinder(3, size - 4, size, m, fn);
            var pos = AlignmentPositions(ver, size);
            int n = pos.Length;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    if ((i == 0 && j == 0) || (i == 0 && j == n - 1) || (i == n - 1 && j == 0)) continue;
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                            Set(m, fn, pos[i] + dx, pos[j] + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
                }
            DrawFormatBits(0, size, m, fn);   // provisional, para reservar las posiciones
            if (ver >= 7)
            {
                int rem = ver;
                for (int i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >> 11) * 0x1F25);
                int vbits = ver << 12 | rem;
                for (int i = 0; i < 18; i++)
                {
                    bool bit = ((vbits >> i) & 1) != 0;
                    int a = size - 11 + i % 3, b = i / 3;
                    Set(m, fn, a, b, bit); Set(m, fn, b, a, bit);
                }
            }
        }

        static void DrawFinder(int x, int y, int size, bool[,] m, bool[,] fn)
        {
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                {
                    int d = Math.Max(Math.Abs(dx), Math.Abs(dy)), xx = x + dx, yy = y + dy;
                    if (xx >= 0 && xx < size && yy >= 0 && yy < size) Set(m, fn, xx, yy, d != 2 && d != 4);
                }
        }

        static int[] AlignmentPositions(int ver, int size)
        {
            if (ver == 1) return new int[0];
            int na = ver / 7 + 2;
            int step = (ver * 8 + na * 3 + 5) / (na * 4 - 4) * 2;
            var r = new int[na];
            r[0] = 6;
            for (int i = na - 1, p = size - 7; i >= 1; i--, p -= step) r[i] = p;
            return r;
        }

        static void DrawFormatBits(int mask, int size, bool[,] m, bool[,] fn)
        {
            int data = FormatEcl << 3 | mask, rem = data;
            for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537);
            int bits = (data << 10 | rem) ^ 0x5412;
            bool B(int i) => ((bits >> i) & 1) != 0;
            for (int i = 0; i <= 5; i++) Set(m, fn, 8, i, B(i));
            Set(m, fn, 8, 7, B(6)); Set(m, fn, 8, 8, B(7)); Set(m, fn, 7, 8, B(8));
            for (int i = 9; i < 15; i++) Set(m, fn, 14 - i, 8, B(i));
            for (int i = 0; i < 8; i++) Set(m, fn, size - 1 - i, 8, B(i));
            for (int i = 8; i < 15; i++) Set(m, fn, 8, size - 15 + i, B(i));
            Set(m, fn, 8, size - 8, true);   // módulo oscuro fijo
        }

        static byte[] AddEccAndInterleave(byte[] data, int ver)
        {
            int nb = NumBlocks[ver], ecc = EccPerBlock[ver];
            int raw = NumRawDataModules(ver) / 8;
            int nShort = nb - raw % nb, shortLen = raw / nb;
            var div = RsDivisor(ecc);
            var blocks = new byte[nb][];
            for (int i = 0, k = 0; i < nb; i++)
            {
                int len = shortLen - ecc + (i < nShort ? 0 : 1);
                var dat = new byte[len];
                Array.Copy(data, k, dat, 0, len);
                k += len;
                var block = new byte[shortLen + 1];
                Array.Copy(dat, block, len);
                var e = RsRemainder(dat, div);
                Array.Copy(e, 0, block, block.Length - ecc, ecc);
                blocks[i] = block;
            }
            var result = new byte[raw];
            for (int i = 0, k = 0; i < blocks[0].Length; i++)
                for (int j = 0; j < nb; j++)
                    if (i != shortLen - ecc || j >= nShort) result[k++] = blocks[j][i];
            return result;
        }

        static int Mul(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--) { z = (z << 1) ^ ((z >> 7) * 0x11D); z ^= ((y >> i) & 1) * x; }
            return z;
        }

        static byte[] RsDivisor(int degree)
        {
            var r = new byte[degree];
            r[degree - 1] = 1;
            int root = 1;
            for (int i = 0; i < degree; i++)
            {
                for (int j = 0; j < r.Length; j++)
                {
                    r[j] = (byte)Mul(r[j], root);
                    if (j + 1 < r.Length) r[j] ^= r[j + 1];
                }
                root = Mul(root, 2);
            }
            return r;
        }

        static byte[] RsRemainder(byte[] data, byte[] div)
        {
            var r = new byte[div.Length];
            foreach (var b in data)
            {
                int f = b ^ r[0];
                Array.Copy(r, 1, r, 0, r.Length - 1);
                r[r.Length - 1] = 0;
                for (int i = 0; i < r.Length; i++) r[i] ^= (byte)Mul(div[i], f);
            }
            return r;
        }

        static void DrawCodewords(byte[] data, int size, bool[,] m, bool[,] fn)
        {
            int i = 0;
            for (int right = size - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5;
                for (int vert = 0; vert < size; vert++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = right - j;
                        bool up = ((right + 1) & 2) == 0;
                        int y = up ? size - 1 - vert : vert;
                        if (!fn[y, x] && i < data.Length * 8)
                        {
                            m[y, x] = ((data[i >> 3] >> (7 - (i & 7))) & 1) != 0;
                            i++;
                        }
                    }
            }
        }

        static void ApplyMask(int k, int size, bool[,] m, bool[,] fn)
        {
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool inv;
                    switch (k)
                    {
                        case 0: inv = (x + y) % 2 == 0; break;
                        case 1: inv = y % 2 == 0; break;
                        case 2: inv = x % 3 == 0; break;
                        case 3: inv = (x + y) % 3 == 0; break;
                        case 4: inv = (x / 3 + y / 2) % 2 == 0; break;
                        case 5: inv = x * y % 2 + x * y % 3 == 0; break;
                        case 6: inv = (x * y % 2 + x * y % 3) % 2 == 0; break;
                        default: inv = ((x + y) % 2 + x * y % 3) % 2 == 0; break;
                    }
                    if (inv && !fn[y, x]) m[y, x] = !m[y, x];
                }
        }

        /// <summary>Penalización estándar (reglas 1, 2, 3 y 4) para elegir la máscara más legible.</summary>
        static int Penalty(int size, bool[,] m)
        {
            int p = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int a = 0; a < size; a++)
                {
                    int run = 1;
                    for (int b = 1; b < size; b++)
                    {
                        bool c = pass == 0 ? m[a, b] : m[b, a], prev = pass == 0 ? m[a, b - 1] : m[b - 1, a];
                        if (c == prev) { run++; if (run == 5) p += 3; else if (run > 5) p++; }
                        else run = 1;
                    }
                    // regla 3: 1011101 con 4 claros a un lado
                    for (int b = 0; b + 10 < size; b++)
                    {
                        bool G(int i) => pass == 0 ? m[a, b + i] : m[b + i, a];
                        bool core = G(4) && !G(5) && G(6) && G(7) && G(8) && !G(9) && G(10);
                        bool core2 = G(0) && !G(1) && G(2) && G(3) && G(4) && !G(5) && G(6);
                        if (core && !G(0) && !G(1) && !G(2) && !G(3)) p += 40;
                        if (core2 && !G(7) && !G(8) && !G(9) && !G(10)) p += 40;
                    }
                }
            for (int y = 0; y < size - 1; y++)
                for (int x = 0; x < size - 1; x++)
                    if (m[y, x] == m[y, x + 1] && m[y, x] == m[y + 1, x] && m[y, x] == m[y + 1, x + 1]) p += 3;
            int dark = 0;
            foreach (var c in m) if (c) dark++;
            int total = size * size;
            int k = (Math.Abs(dark * 20 - total * 10) + total - 1) / total - 1;
            return p + Math.Max(0, k) * 10;
        }
    }
}
