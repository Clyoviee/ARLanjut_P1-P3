
Shader "Custom/DepthMask"
{
    SubShader
    {
        // Digambar lebih awal sebelum objek geometri 3D lainnya
        Tags { "Queue"="Geometry-1" }

        // Mematikan penulisan warna RGB ke layar
        ColorMask 0

        // Mengunci jarak objek ke Z-Buffer
        ZWrite On

        Pass
        {
            // Pass kosong karena tidak ada warna yang dirender
        }
    }
}
