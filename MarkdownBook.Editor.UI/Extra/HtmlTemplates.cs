using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace MarkdownBook.Editor.UI.Extra
{
    class HtmlTemplates
    {
        public const string MainPageTemplate = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>Markdown Preview</title>
        <link rel='stylesheet' 
          href='https://cdnjs.cloudflare.com/ajax/libs/prism/1.29.0/themes/prism-tomorrow.min.css' 
          referrerpolicy='no-referrer' />
    <style>
        body {{ 
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            line-height: 1.6;
            color: #333;
            margin: 20px;
            background-color: #fff;
            min-height: 500px;
        }}
        h1, h2, h3 {{ 
            color: #2c5aa0; 
            margin-top: 24px; 
            margin-bottom: 16px; 
        }}
        code {{ 
            background-color: #f4f4f4; 
            padding: 2px 4px; 
            border-radius: 3px; 
            font-family: 'Consolas', monospace;
        }}
        pre {{ 
            background-color: #f4f4f4; 
            padding: 12px; 
            border-radius: 5px; 
            overflow-x: auto;
            margin: 10px 0;
        }}
        table {{ 
            border-collapse: collapse; 
            width: 100%; 
            margin: 10px 0;
        }}
        th, td {{ 
            border: 1px solid #ddd; 
            padding: 8px; 
            text-align: left;
        }}
        .content {{
               min-height: 500px;  
              }}
        .filler {{
                min-height: 400px;  
                height: 60vh;
              }}
        img {{
                max-width: 100%;
              }}
    </style>
</head>
<body>
<div class='content' id='_HTML_PREV_CONTENT'>
    ...
</div>
<div 
    class='filler'></div>

 <!-- Prism JS -->
    <script src='https://cdnjs.cloudflare.com/ajax/libs/prism/1.29.0/components/prism-core.min.js'
            referrerpolicy='no-referrer'></script>
    <script src='https://cdnjs.cloudflare.com/ajax/libs/prism/1.29.0/plugins/autoloader/prism-autoloader.min.js'
            referrerpolicy='no-referrer'></script>

    <script>

        // Функция для обновления содержимого с параметром
        function updatePreview(text) {{
            document.getElementById('_HTML_PREV_CONTENT').innerHTML = text;
        if (typeof Prism !== 'undefined') {{
                Prism.highlightAll();

            }}

        }}
        
        // Функция для получения данных обратно в C#
        function getPreviewText() {{
            return document.getElementById('_HTML_PREV_CONTENT').innerText || '';
        }}
    

document.addEventListener('click', function(e) {{
    const link = e.target.closest('a');
    if (!link || !link.href) return;
    
    if (e.target.tagName === 'A' && e.target.href.includes('#')) {{
        // Проверяем, что это внутренняя ссылка
        const url = new URL(e.target.href);
        if (url.pathname === window.location.pathname) {{
            // Это якорная ссылка в том же файле - обрабатываем её правильно
            e.preventDefault();
            // Прокручиваем к нужному элементу
            document.getElementById(url.hash.substring(1)).scrollIntoView();
        }}
    }}

    // Проверяем, является ли ссылка внешней (с http/https)
    const isExternal = link.href.startsWith('http://') || 
                      link.href.startsWith('https://') ||
                      link.href.startsWith('//');
    
    // Если это якорная ссылка (#section), делаем дефолтное действие
    if (link.href.startsWith('#') || link.href.startsWith('about:blank')) {{
        return; // Позваем стандартную навигацию по якорю
    }}
    
    // Внешние ссылки - работают как обычно
    if (isExternal) {{
        return;
    }}

    if (!link.href.includes('.md')){{ return; }}
    
    // Внутренние ссылки - перехватываем и отправляем в C#
    e.preventDefault();

    console.log(link.href);
    
    if (window.chrome && window.chrome.webview) {{
        console.log('CALL');
        window.chrome.webview.postMessage(JSON.stringify({{type: 'internal-link-clicked',
            url: link.href,
            text: link.textContent.trim()
        }}));
    }}
}});

function processImagesWithParams() {{
    const images = document.querySelectorAll('img');
    
    images.forEach(img => {{
        const src = img.src;
        
        // Проверяем, есть ли гет-параметры в src
        if (src.includes('?')) {{
            const url = new URL(src);
            const params = new URLSearchParams(url.search);
            
            // Обрабатываем параметры
            if (params.has('width')) {{
                const widthValue = params.get('width');
                if (widthValue.endsWith('prc')) {{
                    const percentage = parseInt(widthValue);
                    img.style.width = percentage + '%';
                }} else if (widthValue.endsWith('px')) {{
                    const pixels = parseInt(widthValue);
                    img.style.width = pixels + 'px';
                }}
            }}
            
            if (params.has('height')) {{
                const heightValue = params.get('height');
                if (heightValue.endsWith('prc')) {{
                    const percentage = parseInt(heightValue);
                    img.style.height = percentage + '%';
                }} else if (heightValue.endsWith('px')) {{
                    const pixels = parseInt(heightValue);
                    img.style.height = pixels + 'px';
                }}
            }}
            
            if (params.has('mw')) {{ // max width
                const maxWidthValue = params.get('mw');
                if (maxWidthValue.endsWith('prc')) {{
                    const percentage = parseInt(maxWidthValue);
                    img.style.maxWidth = percentage + '%';
                }} else if (maxWidthValue.endsWith('px')) {{
                    const pixels = parseInt(maxWidthValue);
                    img.style.maxWidth = pixels + 'px';
                }}
            }}

            if (params.has('position')) {{ // Alignment
                const posValue = params.get('position');
                if (posValue.toLowerCase() == 'center') {{
                    img.style.marginLeft = 'auto';          
                    img.style.marginRight = 'auto';
                    img.style.display = 'block';
                }} else if (posValue.toLowerCase() == 'right') {{
                    img.style.marginLeft = 'auto';
                    img.style.display = 'block';
                }}
            }}

        }}
    }});
}}

// Слушатель изменений в DOM для динамически добавленных изображений
const observer = new MutationObserver(function(mutations) {{
    mutations.forEach(function(mutation) {{
        if (mutation.type === 'childList') {{
            processImagesWithParams();
        }}
    }});
}});

// Начинаем наблюдение за телом документа
observer.observe(document.body, {{
    childList: true,
    subtree: true
}});

</script>

</body>
</html>";


        public static string EmbedImagesInHtml(string html, string imageBasePath)
        {
            return Regex.Replace(
        html,
        @"<img\b([^>]*)\bsrc=""(\.imagesource/[^""]+)""([^>]*)>",
        match =>
        {
            string beforeSrc = match.Groups[1].Value;
            string relativePath = match.Groups[2].Value.Replace(".imagesource/", "") ; // ".imagesource/photo.png"
            string afterSrc = match.Groups[3].Value;

            try
            {
                // Собираем полный путь
                string fullPath = Path.Combine(imageBasePath, relativePath.Replace('/', Path.DirectorySeparatorChar));

                if (!File.Exists(fullPath))
                    return match.Value; // файл не найден — оставляем как есть

                // MIME-тип
                string ext = Path.GetExtension(fullPath).TrimStart('.').ToLowerInvariant();
                string mime = ext switch
                {
                    "jpg" or "jpeg" => "image/jpeg",
                    "png" => "image/png",
                    "gif" => "image/gif",
                    "bmp" => "image/bmp",
                    "webp" => "image/webp",
                    _ => "image/png"
                };

                byte[] bytes = File.ReadAllBytes(fullPath);
                string base64 = Convert.ToBase64String(bytes).Replace("\r", "")
    .Replace("\n", ""); 

                return $"<img{beforeSrc} src=\"{mime};base64,{base64}\"{afterSrc}>";
            }
            catch
            {
                return match.Value;
            }
        },
        RegexOptions.IgnoreCase);
        }

    }



}
