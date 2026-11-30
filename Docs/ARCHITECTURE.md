# معمارية المرحلة الأولى

## هيكل المجلدات
```
Animated-Park-Project/                 جذر المستودع
├── Animated Park Project.slnx         يشير إلى ملف المشروع
└── Animated Park Project/
    ├── GraphicsScene.csproj
    ├── Program.cs                     إعدادات النافذة ونقطة البداية
    ├── Core/
    │   ├── ParkWindow.cs              دورة الحياة والرسم
    │   └── ShaderProgram.cs           ترجمة وربط الشيدر والـ Uniforms
    ├── Objects/
    │   ├── Shapes.cs                  توليد الرؤوس والفهارس (CPU)
    │   ├── Mesh.cs                    VAO / VBO / EBO (GPU)
    │   ├── ColorTestScene.cs          اختبار ألوان الرؤوس
    │   └── ParkElements.cs            فارغ، لعناصر الحديقة لاحقاً
    ├── Shaders/
    │   ├── shader.vert
    │   └── shader.frag
    └── Docs/
        ├── ARCHITECTURE.md
        ├── TEAM_SETUP.md
        └── tasks.md
```

## تدفق البيانات
`Shapes` → `ShapeData` → `Mesh` → Vertex Shader → Fragment Shader → الشاشة

## صيغة الرأس
| location | المحتوى | عدد الأعداد | الإزاحة بالبايت |
|---|---|---|---|
| 0 | الموضع x, y, z | 3 | 0 |
| 1 | اللون r, g, b | 3 | 12 |

حجم الرأس (stride) = 24 بايت.

## الإحداثيات والمصفوفات
- العالم 800×600 والأصل أسفل اليسار، باستخدام إسقاط متعامد.
- داخل الشيدر: `uProjection * uView * uModel * position`.
- داخل C#: مصفوفات OpenTK تُركّب بترتيب التطبيق: `scale * rotation * translation`.
- تُرسل المصفوفات بقيمة `transpose = false`. (LearnOpenTK يستخدم `true` مع ترتيب ضرب معكوس في الشيدر، فلا تخلط بين الأسلوبين.)
- الأشكال تُنشأ بإحداثيات العالم. لتدوير عنصر حول مركزه أنشئه عند (0,0) ثم انقله بـ `uModel`.

## دورة الحياة
| الدالة | المسؤولية |
|---|---|
| OnLoad | الشيدر، الإسقاط، إنشاء الأشكال |
| OnUpdateFrame | الإدخال (ومنطق الحركة لاحقاً) |
| OnRenderFrame | المسح، الرسم، SwapBuffers |
| OnResize | Viewport بنسبة 4:3 |
| OnUnload | Dispose للـ Mesh والشيدر |

## حدود المرحلة الأولى
- سمك الخط 1 بكسل. للخطوط السميكة استخدم مستطيلاً من مثلثين.
- لا توجد شفافية (اللون RGB فقط).

## المراجع
- https://github.com/opentk/LearnOpenTK (Common/Shader.cs ودروس Chapter1)
- https://github.com/Rabbid76/c_sharp_opengl (OpenTK_hello_triangle: رؤوس متداخلة Position + Color)
