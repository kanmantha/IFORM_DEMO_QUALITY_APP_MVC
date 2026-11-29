namespace HealthcareMarketing.Shared;

/// <summary>
/// Single source of truth for marketing copy. The Web app renders these directly
/// for instant SSR, while the API exposes the same data for external clients.
/// </summary>
public static class ContentCatalog
{
    public const string Brand = "MediVantage";
    public const string Tagline = "Healthcare growth, engineered with care.";
    public const string Phone = "+91 98765 43210";
    public const string PhoneHref = "+919876543210";
    public const string Email = "hello@medivantage.in";
    public const string Address = "Uppal, Hyderabad, Telangana 500039, India";

    public static readonly IReadOnlyList<SiteStat> Stats =
    [
        new("200+", "Healthcare brands", "grown with us"),
        new("50+", "Hospitals & clinics", "partnered across India"),
        new("3.2x", "More patient leads", "average in 6 months"),
        new("4.9/5", "Client rating", "from 180+ reviews")
    ];

    public static readonly IReadOnlyList<string> Clients =
    [
        "Renova Hospitals", "Iris Eye Care", "Zenith Clinics", "HealthFirst",
        "Skin Decor", "Nirvitha Hospital", "Meddylist", "Hardhik's Gastro",
        "Cancer Doc", "Sankalp Group", "Evvai Pharma", "Vasu Neuro"
    ];

    public static readonly IReadOnlyList<ServiceItem> Services =
    [
        new(
            "healthcare-seo",
            "Healthcare SEO",
            "Own the search results your patients already trust.",
            "We build locally-dominant search presence for doctors and hospitals — from technical site health and condition-specific landing pages to Google Business Profile optimisation and review velocity. Every ranking maps to a real appointment opportunity.",
            "search", "teal", "Ongoing · 90-day ramp",
            [
                "Local SEO & Google Business Profile",
                "Doctor & specialty landing pages",
                "Technical audits and Core Web Vitals",
                "Ethical, medically reviewed content",
                "Monthly ranking and lead reports"
            ],
            [
                "Keyword and competitor roadmap",
                "12 optimised pages per quarter",
                "GBP posts, Q&A and review strategy",
                "Transparent performance dashboard"
            ]),
        new(
            "patient-acquisition",
            "Paid Patient Acquisition",
            "High-intent ads that convert into booked appointments.",
            "Our performance teams build tightly tracked Google and Meta campaigns around the treatments you want to grow. We optimise to qualified patient enquiries — not vanity clicks — with call tracking, CRM feedback and weekly experimentation.",
            "target", "violet", "Ongoing · 30-day ramp",
            [
                "Google Ads for high-intent treatments",
                "Meta & YouTube awareness campaigns",
                "Conversion-focused landing pages",
                "Call, WhatsApp and form tracking",
                "Cost-per-lead and show-rate optimisation"
            ],
            [
                "Full account structure and creative",
                "Landing page design and copy",
                "Weekly optimisation sprints",
                "ROI dashboard with spend clarity"
            ]),
        new(
            "medical-web-design",
            "Medical Web Design",
            "Websites that feel trustworthy and book appointments.",
            "We design fast, accessible and conversion-led websites for clinics and hospitals. Every template is built around patient psychology: clear specialities, doctor credibility, proof, directions and a frictionless booking path.",
            "code", "blue", "4–6 week sprint",
            [
                "Patient-first UX and information architecture",
                "Mobile-first, accessible components",
                "Online appointment and WhatsApp booking",
                "Doctor profiles and treatment libraries",
                "Analytics, speed and SEO foundations"
            ],
            [
                "Discovery and patient journey workshop",
                "Custom design system and 10–25 pages",
                "CMS training and handover",
                "90 days of post-launch support"
            ]),
        new(
            "reputation",
            "Reputation Management",
            "Turn happy patients into your strongest marketing.",
            "We help practices earn, collect and respond to reviews consistently. Our compliant review workflows, response playbooks and sentiment reporting protect your brand while improving local search performance.",
            "star", "amber", "Ongoing",
            [
                "Automated review request journeys",
                "Google & practice portal monitoring",
                "Professionally written responses",
                "Negative feedback escalation playbook",
                "Monthly sentiment and trust report"
            ],
            [
                "Review audit across 10+ platforms",
                "Response templates and training",
                "Review generation automation",
                "Quarterly reputation health review"
            ]),
        new(
            "content-marketing",
            "Content Marketing",
            "Medical content that educates, ranks and converts.",
            "Our writer-editor-reviewer workflow produces accurate, empathetic content for every stage of the patient journey. Condition guides, doctor thought-leadership, videos and newsletters that build authority without compromising compliance.",
            "pen", "rose", "Ongoing",
            [
                "Medically reviewed condition guides",
                "Doctor personal branding and PR",
                "Short-form video and reels",
                "Email nurture for enquiries",
                "Editorial calendar and governance"
            ],
            [
                "Content strategy and topic clusters",
                "8 published assets per month",
                "Medical review coordination",
                "Performance-led refreshes"
            ]),
        new(
            "analytics",
            "Analytics & Reporting",
            "Know exactly which rupee brought which patient.",
            "We unify ads, website, calls, WhatsApp and CRM data into one decision-ready dashboard. You get clear cost-per-lead, show-rate and revenue views — no vanity metrics and no guessing.",
            "chart", "green", "Setup + ongoing",
            [
                "GA4, Tag Manager and server-side tagging",
                "Call and WhatsApp attribution",
                "CRM and pipeline integration",
                "Custom Looker Studio dashboards",
                "Monthly growth review with recommendations"
            ],
            [
                "Measurement plan and audit",
                "Tracking implementation and QA",
                "Executive dashboard",
                "Monthly insight session"
            ])
    ];

    public static readonly IReadOnlyList<PackageItem> Packages =
    [
        new(
            "visibility",
            "Starter Visibility",
            "For a single specialty clinic ready to be found.",
            2499900,
            "₹24,999",
            "per month · 3 month minimum",
            "Best for local reach",
            false,
            [
                "Local SEO & Google Business Profile",
                "4 optimised pages per quarter",
                "₹20,000 monthly ads budget managed",
                "Review generation workflow",
                "Monthly performance report"
            ]),
        new(
            "growth",
            "Growth Engine",
            "For multi-doctor practices that want predictable patient flow.",
            4999900,
            "₹49,999",
            "per month · 3 month minimum",
            "Most popular",
            true,
            [
                "Everything in Starter Visibility",
                "12 optimised pages per quarter",
                "₹60,000 monthly ads budget managed",
                "Conversion landing pages & call tracking",
                "Content marketing + doctor branding",
                "Weekly optimisation and dedicated manager"
            ]),
        new(
            "authority",
            "Market Leader",
            "For hospitals and groups building a category-defining brand.",
            8999900,
            "₹89,999",
            "per month · 6 month minimum",
            "For multi-location groups",
            false,
            [
                "Everything in Growth Engine",
                "Unlimited page optimisation",
                "₹1,50,000 monthly ads budget managed",
                "PR, video and reputation programmes",
                "Advanced CRM and pipeline attribution",
                "Executive reporting and quarterly strategy"
            ]),
        new(
            "website",
            "Website Sprint",
            "A one-time, conversion-focused website rebuild.",
            5999900,
            "₹59,999",
            "one-time project · 4–6 week delivery",
            "One-time project",
            false,
            [
                "Patient journey workshop",
                "Custom design system, up to 20 pages",
                "Appointment and WhatsApp booking",
                "SEO, speed and accessibility foundations",
                "CMS training and 90-day support"
            ])
    ];

    public static readonly IReadOnlyList<CaseStudy> CaseStudies =
    [
        new("Renova Neelima Hospital", "Multi-speciality Hospital", "Sanath Nagar, Hyderabad",
            "+320% organic traffic in six months",
            "A technical rebuild, local authority programme and service-line landing pages turned search into the hospital's fastest-growing referral channel.",
            "teal", "RN", "+320%", "Organic traffic", "2.5x", "Patient enquiries", ["Healthcare SEO", "Web Design"]),
        new("Dr. Sandeep Tula", "Radiation Oncologist", "Hyderabad",
            "₹12 cost per qualified patient lead",
            "High-intent campaign restructuring and a dedicated treatment funnel brought oncology enquiries down to a fraction of the previous cost.",
            "violet", "ST", "₹12", "Cost per lead", "98%", "Review score", ["Paid Ads", "Reputation"]),
        new("Dr. Rajesh Bollam", "Medical Oncologist", "Hyderabad",
            "50,000+ monthly reach with 4.2x ROAS",
            "A doctor-first content and social programme built trust at scale and converted authority into consultations.",
            "rose", "RB", "50k+", "Monthly reach", "4.2x", "Return on ad spend", ["Content", "Social Media"]),
        new("Dr. Vidya Tickoo", "Endocrinologist", "Hyderabad",
            "180+ new patients every month",
            "Local SEO and precise paid search made her the first choice for diabetes and thyroid care in her catchment.",
            "amber", "VT", "180+", "New patients / mo", "#1", "Local ranking", ["SEO", "Paid Ads"]),
        new("Nirvitha Hospital", "Women's Health & Neurology", "Hyderabad",
            "+150% appointment bookings",
            "A new booking journey, review automation and condition-led campaigns removed friction from the patient decision.",
            "blue", "NH", "+150%", "Appointments", "3x", "Marketing ROI", ["Web Design", "Lead Gen"]),
        new("Skin Decor", "Dermatology Clinic", "Hyderabad",
            "200% more profile views in 90 days",
            "Personal branding, editorial PR and a consistent content voice positioned the doctor as a trusted skin expert.",
            "green", "SD", "200%", "Profile views", "10+", "Media features", ["Branding", "PR"])
    ];

    public static readonly IReadOnlyList<Testimonial> Testimonials =
    [
        new("Dr. Rajesh Kumar Bollam", "Medical Oncologist",
            "Within three months, our new-patient enquiries tripled. The team genuinely understands the medical space and never compromises on credibility.",
            "RB", "teal"),
        new("Dr. Mounika Chahar", "Dermatologist, Skin Decor",
            "Paid campaigns finally brought quality patient leads at a fraction of what we spent before. ROI was visible in weeks, not months.",
            "MC", "violet"),
        new("Dr. Sandeep Tula", "Radiation Oncologist",
            "Our Google rating moved from 3.2 to 4.8 in four months. The review system they built changed how patients perceive us.",
            "ST", "rose"),
        new("Mrs. Anitha Rao", "Operations Head, Nirvitha Hospital",
            "The reporting is refreshingly honest. We can see exactly which campaign produced which appointment, and decisions are much faster now.",
            "AR", "blue"),
        new("Dr. Vidya Tickoo", "Endocrinologist",
            "They built our website around how patients actually choose a doctor. Bookings improved before we even finished the content phase.",
            "VT", "amber")
    ];

    public static readonly IReadOnlyList<BlogPost> Posts =
    [
        new("local-seo-for-doctors",
            "The 2026 playbook for local SEO for doctors",
            "Healthcare SEO", "A practical framework for Google Business Profile, location pages and review velocity — built for clinics, not generic businesses.",
            "MediVantage Editorial", "12 Nov 2026", "7 min read", "teal",
            [
                "Patients rarely start with a brand name. They start with a symptom, a speciality and a location. Your local search presence has to answer all three before a competitor does.",
                "## Start with the Google Business Profile",
                "Categories, service descriptions, doctor photos and weekly posts signal relevance. Most clinics set this up once and forget it. Treat it like a living channel: add posts, answer questions and keep the booking link current.",
                "## Build one page per treatment and location",
                "A single 'services' page cannot rank for every treatment in every neighbourhood. Create focused pages that combine a condition, the treatment offered and the area served — then support them with medically reviewed content.",
                "## Make reviews a weekly habit",
                "Review velocity and response rate influence both trust and local rankings. Ask at the right moment: after the appointment, not months later. Respond to every review with empathy and without revealing patient details.",
                "## Measure appointments, not impressions",
                "Connect call tracking and form submissions to your analytics. The goal is a booked patient, not a ranking report. Review cost per appointment monthly and double down on what converts."
            ]),
        new("google-ads-for-clinics",
            "Google Ads for clinics: what actually converts in 2026",
            "Paid Acquisition", "From search intent to show-rate, here is how we structure campaigns that produce booked patients instead of expensive clicks.",
            "MediVantage Performance Team", "28 Oct 2026", "6 min read", "violet",
            [
                "Healthcare advertising is unforgiving. A broad campaign can spend your budget on informational searches while the patients you want go elsewhere.",
                "## Separate intent from curiosity",
                "High-intent terms signal action: 'oncologist near me', 'book MRI Hyderabad', 'IVF consultation cost'. Educational searches still matter, but they belong in a separate campaign with a different landing page and expectation.",
                "## Send every click to a purpose-built page",
                "Your homepage is not a landing page. Match the ad to a page with one message, one proof point and one clear booking action. Add WhatsApp as a second path for patients who prefer to talk.",
                "## Optimise for show-rate, not just leads",
                "A cheap lead that never shows up is expensive. Feed attendance data back into the campaign and let the algorithm learn which enquiries become real appointments.",
                "## Protect trust with compliant creative",
                "Avoid exaggerated claims, be careful with before-and-after imagery and make sure every offer is honest. In healthcare, credibility is the conversion lever."
            ]),
        new("patient-first-website",
            "What a patient-first healthcare website really needs",
            "Web Design", "Speed, clarity and credibility are the three pillars. A short audit checklist you can use on your own site today.",
            "MediVantage Design Studio", "09 Oct 2026", "5 min read", "blue",
            [
                "A patient deciding on a doctor is anxious and short on time. Your website has one job: make the next step obvious and feel safe.",
                "## Answer the first five questions immediately",
                "Who is the doctor? What do they treat? Where are you? How do I book? What will it cost? If a visitor has to hunt for any of these, you lose them.",
                "## Design for thumbs, not desktops",
                "Most healthcare searches happen on mobile. Put tap targets first, keep forms short and make WhatsApp or call available without scrolling.",
                "## Show proof in human terms",
                "Real doctor photos, verified qualifications, patient stories and clear directions build more trust than stock imagery and buzzwords.",
                "## Treat accessibility as a growth feature",
                "Readable contrast, semantic headings and descriptive links help every patient — and they help search engines understand your pages too."
            ]),
        new("review-automation",
            "Review automation without losing the human touch",
            "Reputation", "How to ask consistently, respond carefully and build a 4.8-star reputation that patients actually trust.",
            "MediVantage Reputation Team", "21 Sep 2026", "6 min read", "amber",
            [
                "Reviews are the modern word-of-mouth. The practices that win are not the ones with the most reviews — they are the ones with the most consistent, genuine ones.",
                "## Ask at the moment of relief",
                "The best time to request a review is right after a patient says they feel better or thanks your team. That positive moment produces specific, heartfelt feedback.",
                "## Keep the ask simple",
                "One short message, one direct link, no forms. Make it easy on mobile and never ask for a five-star rating explicitly — ask for an honest experience.",
                "## Respond with care and brevity",
                "Thank the patient, reference what they mentioned and invite them back. For negative feedback, move the conversation private and never share clinical details.",
                "## Use feedback as an operations signal",
                "Review themes are a free patient-experience survey. Share them with your front desk and clinical team every month."
            ])
    ];

    public static PackageItem? FindPackage(string id) =>
        Packages.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public static ServiceItem? FindService(string slug) =>
        Services.FirstOrDefault(s => s.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));

    public static BlogPost? FindPost(string slug) =>
        Posts.FirstOrDefault(p => p.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));

    public static ContentSnapshot Snapshot() =>
        new(Services, Packages, CaseStudies, Testimonials, Posts, Stats, Clients);
}
