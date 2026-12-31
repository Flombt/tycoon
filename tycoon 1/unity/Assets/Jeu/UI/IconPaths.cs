// Pictogrammes : générés depuis js/ui/icons.js, mêmes tracés SVG (24 × 24).
using System.Collections.Generic;

namespace Usine
{
    public static partial class Icons
    {
        static readonly Dictionary<string, string> paths = new Dictionary<string, string>
        {
            ["gem"] = @"<path fill='#17c3b8' d='M6 3h12l4 6-10 12L2 9z'/><path fill='#7ff0e4' d='M6 3l2 6H2zM18 3l-2 6h6z'/><path fill='#fff' fill-opacity='.85' d='M9 3h6l1 6H8z'/><path fill='#0b8f8b' d='M12 21L8 9h8z'/>",
            ["coin"] = @"<circle cx='12' cy='12' r='10' fill='#e79a12'/><circle cx='12' cy='11.2' r='9.2' fill='#ffc233'/><circle cx='12' cy='11.2' r='6.6' fill='#ffd976'/><path fill='#c87a07' d='M12 6.6l1.4 2.9 3.2.4-2.3 2.2.6 3.2-2.9-1.6-2.9 1.6.6-3.2-2.3-2.2 3.2-.4z'/>",
            ["book"] = @"<path d='M4 4.5C6.6 3.6 9.6 3.8 12 5.4c2.4-1.6 5.4-1.8 8-.9V19c-2.6-.8-5.6-.6-8 1-2.4-1.6-5.4-1.8-8-1z' fill='#ff8a3c'/><path d='M12 5.4V20' stroke='#fff' stroke-width='1.6'/><path d='M6.4 8.2c1.2-.2 2.3 0 3.4.5M6.4 11.6c1.2-.2 2.3 0 3.4.5M17.6 8.2c-1.2-.2-2.3 0-3.4.5M17.6 11.6c-1.2-.2-2.3 0-3.4.5' stroke='#fff' stroke-width='1.5' fill='none' stroke-linecap='round'/>",
            ["factory"] = @"<path fill='currentColor' d='M3 21V10l5 3.4V10l5 3.4V10l3 2V4h3.4L21 21zM6 15.6v2.6h2.6v-2.6zm4.8 0v2.6h2.6v-2.6zm4.8 0v2.6h2.6v-2.6z' fill-rule='evenodd'/>",
            ["gear"] = @"<path fill='currentColor' fill-rule='evenodd' d='M10.2 2h3.6l.6 2.7 1.8.8 2.4-1.5 2.5 2.6-1.5 2.4.7 1.7 2.7.6v3.5l-2.7.6-.7 1.8 1.5 2.3-2.5 2.6-2.4-1.5-1.8.7-.6 2.7h-3.6l-.6-2.7-1.8-.7-2.3 1.5L3 19.5l1.5-2.3-.8-1.8L1 14.8v-3.5l2.7-.6.8-1.7L3 6.6 5.5 4l2.3 1.5 1.8-.8zM12 8.6a3.5 3.5 0 100 7 3.5 3.5 0 000-7z'/>",
            ["target"] = @"<path fill='none' stroke='currentColor' stroke-width='2.4' stroke-linecap='round' d='M12 2.5v4M12 17.5v4M2.5 12h4M17.5 12h4'/><circle cx='12' cy='12' r='5.4' fill='none' stroke='currentColor' stroke-width='2.4'/><circle cx='12' cy='12' r='1.8' fill='currentColor'/>",
            ["close"] = @"<path stroke='currentColor' stroke-width='3.2' stroke-linecap='round' d='M6 6l12 12M18 6L6 18'/>",
            ["star"] = @"<path fill='currentColor' d='M12 2.4l2.9 6.1 6.7.8-4.9 4.6 1.3 6.6L12 17.2l-6 3.3 1.3-6.6L2.4 9.3l6.7-.8z'/>",
            ["bolt"] = @"<path fill='currentColor' d='M13.6 2L4.6 13.6h5.9L9.4 22l9.4-12.2h-6z'/>",
            ["chevron"] = @"<path fill='none' stroke='currentColor' stroke-width='3' stroke-linecap='round' stroke-linejoin='round' d='M9 5.5l6.5 6.5L9 18.5'/>",
            ["check"] = @"<path fill='none' stroke='currentColor' stroke-width='3.4' stroke-linecap='round' stroke-linejoin='round' d='M5 12.8l4.6 4.7L19 7'/>",
            ["lock"] = @"<path fill='currentColor' fill-rule='evenodd' d='M7 10V7.5a5 5 0 0110 0V10h1.5v11h-13V10zm2.4 0h5.2V7.6a2.6 2.6 0 00-5.2 0zM12 13.5a1.6 1.6 0 00-.8 3V18h1.6v-1.5a1.6 1.6 0 00-.8-3z'/>",
            ["queue"] = @"<circle cx='7' cy='7.6' r='2.7' fill='currentColor'/><circle cx='16.4' cy='8.4' r='2.3' fill='currentColor' fill-opacity='.6'/><path fill='currentColor' d='M2.6 18.6c0-4 1.8-6.6 4.4-6.6s4.4 2.6 4.4 6.6z'/><path fill='currentColor' fill-opacity='.6' d='M13 18.6c.1-3.4 1.4-5.8 3.5-5.8 2.2 0 3.8 2.3 3.9 5.8z'/>",
            ["post"] = @"<path fill='currentColor' d='M3 19h18v2.2H3zM5 17V9.6h3V17zm5.6 0V5h3v12zm5.6 0v-5.4h3V17z'/>",
            ["clock"] = @"<circle cx='12' cy='12' r='8.8' fill='none' stroke='currentColor' stroke-width='2.6'/><path fill='none' stroke='currentColor' stroke-width='2.6' stroke-linecap='round' d='M12 7v5.2l3.4 2'/>",
            ["machine"] = @"<path fill='currentColor' d='M3 19h11v2.4H3zM5.4 17.6L4 12.4l5-5.3 5.2 1.5 4.6-3.4 1.8 2.3-5.4 4.2-4.8-1.2-2.6 2.7 1.2 4.4z'/><circle cx='8.6' cy='8' r='2.6' fill='currentColor'/><path fill='currentColor' d='M18.4 9.6l3.2-1.6.8 1.8-3 1.8z'/>",
            ["crew"] = @"<path fill='currentColor' d='M6.8 9h10.4c0-3-2-5.2-5.2-5.2S6.8 6 6.8 9zM5.4 9.6h13.2v1.8H5.4z'/><path fill='currentColor' d='M8 12.4h8a4 4 0 01-8 0zM4 21.4c0-3.6 3-5.4 8-5.4s8 1.8 8 5.4z'/>",
            ["medal"] = @"<path fill='currentColor' fill-opacity='.65' d='M6.6 2h4l2.4 5.4-3.4 1.5zm10.8 0h-4L11 7.4l3.4 1.5z'/><circle cx='12' cy='14.6' r='6.8' fill='currentColor'/><path fill='#fff' d='M12 10.4l1.2 2.5 2.7.3-2 1.9.5 2.7-2.4-1.3-2.4 1.3.5-2.7-2-1.9 2.7-.3z'/>",
            ["film"] = @"<path fill='currentColor' fill-rule='evenodd' d='M3 5h18v14H3zm7 3.4v7.2l5.8-3.6z'/>",
            ["gift"] = @"<path fill='currentColor' d='M3 8.5h8V12H3zm10 0h8V12h-8zM4.4 13.6H11V21H4.4zm8.6 0h6.6V21H13z'/><path fill='none' stroke='currentColor' stroke-width='2' d='M12 8.4C9.4 8.4 6.4 7.6 6.6 5.2 6.9 2.6 11 3.4 12 8.4c1-5 5.1-5.8 5.4-3.2.2 2.4-2.8 3.2-5.4 3.2z'/>",
            ["cars"] = @"<path fill='currentColor' d='M3 16.6v-4l2.4-1.1L7.6 7h7.6l3.1 4.4 2.9.9v4.3h-2a2.5 2.5 0 01-5 0H9.8a2.5 2.5 0 01-5 0zM8.8 8.8l-1.2 2.6h3.6V8.8zm4.2 0v2.6h3.2l-1.8-2.6z' fill-rule='evenodd'/><circle cx='7.3' cy='17' r='1.6' fill='currentColor'/><circle cx='16.7' cy='17' r='1.6' fill='currentColor'/>",
            ["chassis"] = @"<path fill='currentColor' d='M3 10.6h18v2.8H3z'/><circle cx='6.6' cy='7' r='2.7' fill='currentColor'/><circle cx='17.4' cy='7' r='2.7' fill='currentColor'/><circle cx='6.6' cy='17' r='2.7' fill='currentColor'/><circle cx='17.4' cy='17' r='2.7' fill='currentColor'/>",
            ["moteurs"] = @"<path fill='currentColor' d='M8 5h8v2.4h-2.6V9H17l2 2.4h2.4v6H19L17 20H8.6L6 17.4H4.6v3H2.4v-9h2.2v3H6V9h5V7.4H8z'/>",
            ["carrosserie"] = @"<path fill='currentColor' d='M2.4 16v-4.2L5.6 10l3-4h7.6l3.4 4.6 2 .9V16h-1.8a2.9 2.9 0 00-5.6 0H9.8a2.9 2.9 0 00-5.6 0z'/>",
            ["peinture"] = @"<path fill='currentColor' d='M4 3h13v2h3v7h-7v2.4h1.4V22H9.8v-7.6h1.4V10.2H18V6.8h-1V9H4z'/>",
            ["habitacle"] = @"<path fill='currentColor' d='M6.4 2.6h3.4L12 13h6.6v3.2H9.2zM7 17.6h12V21H7z'/>",
            ["vitrages"] = @"<path fill='currentColor' fill-rule='evenodd' d='M6.6 5h10.8L22 18.6H2zm1.8 2.4L5.4 16h13.2l-3-8.6z'/><path fill='currentColor' d='M10 9h2l-2.2 5.6h-2z'/>",
            ["electronique"] = @"<path fill='currentColor' fill-rule='evenodd' d='M7 7h10v10H7zm2.6 2.6v4.8h4.8V9.6z'/><path stroke='currentColor' stroke-width='2' d='M9.5 2.6V7m5-4.4V7m-5 10v4.4m5-4.4v4.4M2.6 9.5H7m-4.4 5H7m10-5h4.4m-4.4 5h4.4'/>",
            ["controle"] = @"<path fill='currentColor' fill-rule='evenodd' d='M12 2l8 3v6.4c0 5-3.2 8.6-8 10.6-4.8-2-8-5.6-8-10.6V5zm-1.2 13.6l6-6.4-1.9-1.7-4.2 4.5-1.9-1.9-1.8 1.8z'/>",
            ["soufflerie"] = @"<path fill='none' stroke='currentColor' stroke-width='2.6' stroke-linecap='round' d='M2.6 8.6h10.8a2.8 2.8 0 10-2.7-3.5M2.6 12.7h16a2.9 2.9 0 11-2.8 3.7M2.6 16.8h7.6a2.2 2.2 0 11-2 3'/>",
            ["circuit"] = @"<path fill='currentColor' d='M4 2.6h2.4V22H4z'/><path fill='currentColor' fill-rule='evenodd' d='M6.4 4H21v10H6.4zm3.6 0v3.3h3.7V4zm7.3 0h-3.6v3.3h3.6zM6.4 7.3v3.4H10V7.3zm7.3 0v3.4h3.6V7.3zM10 10.7V14h3.7v-3.3zm7.3 0V14H21v-3.3z'/>",
            ["showroom"] = @"<path fill='currentColor' d='M3 4h18l1.2 5a2.7 2.7 0 01-5.1.8 2.9 2.9 0 01-5.1 0 2.9 2.9 0 01-5.1 0A2.7 2.7 0 011.8 9zM4 13h16v8H4z'/>",
            ["parc"] = @"<path fill='currentColor' fill-rule='evenodd' d='M4 3h16v18H4zm4.6 3.4v11.2h2.6V14h1.6a3.8 3.8 0 000-7.6zm2.6 2.3h1.5a1.5 1.5 0 010 3h-1.5z'/>",
            ["land"] = @"<path fill='currentColor' d='M12 3l10 5.4-10 5.4L2 8.4z'/><path fill='currentColor' fill-opacity='.6' d='M2 11.6l10 5.4 10-5.4V15l-10 5.6L2 15z'/>",
            ["trophy"] = @"<path fill='currentColor' d='M7 3h10v2h4c0 4-1.6 6.5-4.5 7A5 5 0 0113.3 15v2.6H17V21H7v-3.4h3.7V15a5 5 0 01-3.2-3C4.6 11.5 3 9 3 5h4z'/>",
            ["help"] = @"<path fill='none' stroke='currentColor' stroke-width='3' stroke-linecap='round' d='M8.2 8.6a3.9 3.9 0 117 2.4c-1.2 1.3-3.2 1.6-3.2 4'/><circle cx='12' cy='19.3' r='1.9' fill='currentColor'/>",
            ["gem-clair"] = @"<path fill='#d6fffa' d='M6 3h12l4 6-10 12L2 9z'/><path fill='#7ff0e4' d='M6 3l2 6H2zM18 3l-2 6h6z'/><path fill='#fff' fill-opacity='.85' d='M9 3h6l1 6H8z'/><path fill='#0b8f8b' d='M12 21L8 9h8z'/>",          // sur la pastille turquoise
            ["motif"] = @"<path fill='#fff' d='M8 22v-5l4-2 3-5h9l4 5 4 1v6h-3a3 3 0 01-6 0h-6a3 3 0 01-6 0z'/><path fill='#fff' d='M44 50v-5l4-2 3-5h9l4 5 4 1v6h-3a3 3 0 01-6 0h-6a3 3 0 01-6 0z'/>"      // fond des feuilles, 72 × 56
        };
    }
}
