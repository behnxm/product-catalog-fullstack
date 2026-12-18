using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain.Entities;
using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.ValueObjects;

namespace ProductCatalog.Infrastructure.Persistence.Seeding;

public sealed class DatabaseSeeder(ProductCatalogDbContext dbContext)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await dbContext.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        // Level 1: Root categories
        var electronics = Category.Create(
            "Electronics",
            "Precision computing hardware, peripherals, and studio audio gear.",
            parentCategoryId: null,
            displayOrder: 1);

        var homeKitchen = Category.Create(
            "Home & Kitchen",
            "Specialty brewing equipment and precision countertop appliances.",
            parentCategoryId: null,
            displayOrder: 2);

        var officeFurniture = Category.Create(
            "Office Furniture",
            "Ergonomic seating and modular studio workstation furniture.",
            parentCategoryId: null,
            displayOrder: 3);

        // Level 2: Mid-tier categories
        var computersTablets = Category.Create(
            "Computers & Tablets",
            "Workstations, ultrabooks, and tactile input hardware.",
            parentCategoryId: electronics.Id,
            displayOrder: 1);

        var audioHeadphones = Category.Create(
            "Audio & Headphones",
            "Reference monitors, studio headphones, and DAC amplifiers.",
            parentCategoryId: electronics.Id,
            displayOrder: 2);

        var coffeeEspresso = Category.Create(
            "Coffee & Espresso",
            "Dual-boiler espresso machines, grinders, and barista tools.",
            parentCategoryId: homeKitchen.Id,
            displayOrder: 1);

        // Level 3: Leaf categories
        var laptops = Category.Create(
            "Laptops",
            "Developer and creative workstation laptops with modular upgrades.",
            parentCategoryId: computersTablets.Id,
            displayOrder: 1);

        var keyboards = Category.Create(
            "Mechanical Keyboards",
            "CNC aluminum custom mechanical keyboards and switch kits.",
            parentCategoryId: computersTablets.Id,
            displayOrder: 2);

        var studioHeadphones = Category.Create(
            "Studio Headphones",
            "Open-back and closed-back planar and dynamic reference headphones.",
            parentCategoryId: audioHeadphones.Id,
            displayOrder: 1);

        var espressoMachines = Category.Create(
            "Espresso Machines",
            "PID-controlled commercial and prosumer espresso brewers.",
            parentCategoryId: coffeeEspresso.Id,
            displayOrder: 1);

        var ergonomicChairs = Category.Create(
            "Ergonomic Chairs",
            "Adjustable lumbar task chairs engineered for long sessions.",
            parentCategoryId: officeFurniture.Id,
            displayOrder: 1);

        await dbContext.Categories.AddRangeAsync(
            [
                electronics,
                homeKitchen,
                officeFurniture,
                computersTablets,
                audioHeadphones,
                coffeeEspresso,
                laptops,
                keyboards,
                studioHeadphones,
                espressoMachines,
                ergonomicChairs
            ],
            cancellationToken);

        var products = BuildSeedProducts(
            laptops.Id,
            keyboards.Id,
            studioHeadphones.Id,
            audioHeadphones.Id,
            espressoMachines.Id,
            coffeeEspresso.Id,
            ergonomicChairs.Id,
            computersTablets.Id);

        await dbContext.Products.AddRangeAsync(products, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static List<Product> BuildSeedProducts(
        Guid laptopsCategoryId,
        Guid keyboardsCategoryId,
        Guid studioHeadphonesCategoryId,
        Guid audioCategoryId,
        Guid espressoCategoryId,
        Guid coffeeCategoryId,
        Guid chairsCategoryId,
        Guid computersCategoryId)
    {
        var products = new List<Product>();

        // 1. Laptop
        var laptop = Product.Create(
            "ProBook Studio 16 Workstation",
            "16-inch 120Hz matte workstation engineered for compilation, 3D rendering, and low-noise thermal sustained loads.",
            Money.NonNegative(1499.00m, "USD"),
            laptopsCategoryId);

        var laptopGrade = laptop.AddOptionGroup("Quality Grade", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 1);
        laptopGrade.AddOption("Grade 1 — Factory Prime", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        laptopGrade.AddOption("Grade 2 — Open Box / Minor Cosmetic", PriceAdjustmentType.FixedAmount, -140m, isDefault: false, displayOrder: 2);

        var laptopWarranty = laptop.AddOptionGroup("Warranty", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 2);
        laptopWarranty.AddOption("No Extended Warranty", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        laptopWarranty.AddOption("12-Month Standard Warranty", PriceAdjustmentType.FixedAmount, 89m, isDefault: false, displayOrder: 2);
        laptopWarranty.AddOption("24-Month Gold Replacement Warranty", PriceAdjustmentType.FixedAmount, 169m, isDefault: false, displayOrder: 3);

        var laptopAddons = laptop.AddOptionGroup("Add-ons & Protection", OptionSelectionType.MultiSelect, isRequired: false, displayOrder: 3);
        laptopAddons.AddOption("Express Priority Protection (+8%)", PriceAdjustmentType.Percentage, 8m, isDefault: false, displayOrder: 1);
        laptopAddons.AddOption("140W GaN Travel Charger", PriceAdjustmentType.FixedAmount, 65m, isDefault: false, displayOrder: 2);
        laptopAddons.AddOption("Ballistic Sleeve Case", PriceAdjustmentType.FixedAmount, 39m, isDefault: false, displayOrder: 3);
        products.Add(laptop);

        // 2. Mechanical Keyboard
        var keyboard = Product.Create(
            "Tactile75 CNC Mechanical Keyboard",
            "Gasket-mounted 75% anodized aluminum mechanical keyboard with hot-swappable PCB and QMK/VIA firmware.",
            Money.NonNegative(219.00m, "USD"),
            keyboardsCategoryId);

        var kbGrade = keyboard.AddOptionGroup("Quality Grade", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 1);
        kbGrade.AddOption("Grade 2 — Standard Batch", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        kbGrade.AddOption("Grade 1 — Hand-Matched Anodizing", PriceAdjustmentType.FixedAmount, 45m, isDefault: false, displayOrder: 2);

        var kbWarranty = keyboard.AddOptionGroup("Warranty", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 2);
        kbWarranty.AddOption("Standard 1-Year PCB Coverage", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        kbWarranty.AddOption("24-Month Gold Swap Warranty", PriceAdjustmentType.FixedAmount, 35m, isDefault: false, displayOrder: 2);

        var kbAddons = keyboard.AddOptionGroup("Accessories", OptionSelectionType.MultiSelect, isRequired: false, displayOrder: 3);
        kbAddons.AddOption("Coiled Aviator Cable", PriceAdjustmentType.FixedAmount, 28m, isDefault: false, displayOrder: 1);
        kbAddons.AddOption("Walnut Wrist Rest", PriceAdjustmentType.FixedAmount, 34m, isDefault: false, displayOrder: 2);
        kbAddons.AddOption("Gift Presentation Box", PriceAdjustmentType.FixedAmount, 12m, isDefault: false, displayOrder: 3);
        products.Add(keyboard);

        // 3. Studio Headphones
        var headphones = Product.Create(
            "Aether Planar Reference Headphones",
            "Open-back 100mm planar magnetic studio headphones tuned for mastering accuracy and wide soundstage separation.",
            Money.NonNegative(549.00m, "USD"),
            studioHeadphonesCategoryId);

        var hpGrade = headphones.AddOptionGroup("Quality Grade", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 1);
        hpGrade.AddOption("Grade 1 — Matched Driver Pair", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        hpGrade.AddOption("Grade 2 — B-Stock Studio Refurb", PriceAdjustmentType.FixedAmount, -80m, isDefault: false, displayOrder: 2);

        var hpWarranty = headphones.AddOptionGroup("Warranty", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 2);
        hpWarranty.AddOption("No Extended Warranty", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        hpWarranty.AddOption("12-Month Driver Protection", PriceAdjustmentType.FixedAmount, 45m, isDefault: false, displayOrder: 2);
        hpWarranty.AddOption("24-Month Gold Coverage", PriceAdjustmentType.FixedAmount, 85m, isDefault: false, displayOrder: 3);

        var hpAddons = headphones.AddOptionGroup("Studio Extras", OptionSelectionType.MultiSelect, isRequired: false, displayOrder: 3);
        hpAddons.AddOption("Balanced XLR Cable", PriceAdjustmentType.FixedAmount, 55m, isDefault: false, displayOrder: 1);
        hpAddons.AddOption("Hard Travel Case", PriceAdjustmentType.FixedAmount, 29m, isDefault: false, displayOrder: 2);
        hpAddons.AddOption("Individual Frequency Calibration (+6%)", PriceAdjustmentType.Percentage, 6m, isDefault: false, displayOrder: 3);
        products.Add(headphones);

        // 4. Desktop DAC/Amp (Audio parent category)
        var dacAmp = Product.Create(
            "Meridian Balanced DAC & Headphone Amp",
            "Dual-mono discrete Class-A desktop DAC and balanced headphone amplifier with precision relay volume control.",
            Money.NonNegative(389.00m, "USD"),
            audioCategoryId);

        var dacGrade = dacAmp.AddOptionGroup("Quality Grade", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 1);
        dacGrade.AddOption("Grade 1 — New Factory Seal", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        dacGrade.AddOption("Grade 2 — Certified Display Unit", PriceAdjustmentType.FixedAmount, -45m, isDefault: false, displayOrder: 2);

        var dacWarranty = dacAmp.AddOptionGroup("Warranty", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 2);
        dacWarranty.AddOption("Standard Manufacturer Warranty", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        dacWarranty.AddOption("24-Month Gold Replacement", PriceAdjustmentType.FixedAmount, 59m, isDefault: false, displayOrder: 2);
        products.Add(dacAmp);

        // 5. Espresso Machine
        var espresso = Product.Create(
            "Barista Dual-Boiler PID Espresso Machine",
            "Commercial-grade E61 grouphead espresso machine with independent steam and brew stainless boilers and rotary pump.",
            Money.NonNegative(1850.00m, "USD"),
            espressoCategoryId);

        var espGrade = espresso.AddOptionGroup("Quality Grade", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 1);
        espGrade.AddOption("Grade 1 — Bench-Tested Prime", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        espGrade.AddOption("Grade 2 — Crate Blemish", PriceAdjustmentType.FixedAmount, -150m, isDefault: false, displayOrder: 2);

        var espWarranty = espresso.AddOptionGroup("Warranty", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 2);
        espWarranty.AddOption("12-Month Parts Warranty", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        espWarranty.AddOption("24-Month On-Site Technician Plan", PriceAdjustmentType.FixedAmount, 195m, isDefault: false, displayOrder: 2);

        var espAddons = espresso.AddOptionGroup("Barista Calibration & Add-ons", OptionSelectionType.MultiSelect, isRequired: false, displayOrder: 3);
        espAddons.AddOption("Commercial Heavy-Duty Calibration (+10%)", PriceAdjustmentType.Percentage, 10m, isDefault: false, displayOrder: 1);
        espAddons.AddOption("Bottomless Walnut Portafilter", PriceAdjustmentType.FixedAmount, 75m, isDefault: false, displayOrder: 2);
        espAddons.AddOption("Inline Water Softener Kit", PriceAdjustmentType.FixedAmount, 49m, isDefault: false, displayOrder: 3);
        products.Add(espresso);

        // 6. Burr Grinder (Coffee & Espresso category)
        var grinder = Product.Create(
            "Monolith 64mm Flat-Burr Grinder",
            "Low-retention single-dose espresso and filter coffee grinder with variable RPM brushless motor.",
            Money.NonNegative(620.00m, "USD"),
            coffeeCategoryId);

        var grGrade = grinder.AddOptionGroup("Quality Grade", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 1);
        grGrade.AddOption("Grade 2 — Standard Steel Burrs", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        grGrade.AddOption("Grade 1 — DLC Coated Precision Burrs", PriceAdjustmentType.FixedAmount, 110m, isDefault: false, displayOrder: 2);

        var grAddons = grinder.AddOptionGroup("Add-ons", OptionSelectionType.MultiSelect, isRequired: false, displayOrder: 2);
        grAddons.AddOption("RDT Atomizer & Dosing Cup", PriceAdjustmentType.FixedAmount, 32m, isDefault: false, displayOrder: 1);
        grAddons.AddOption("Alignment & Burr Seasoning (+5%)", PriceAdjustmentType.Percentage, 5m, isDefault: false, displayOrder: 2);
        products.Add(grinder);

        // 7. Ergonomic Chair
        var chair = Product.Create(
            "AeroMesh Pro Task Chair",
            "Breathable elastomeric suspension task chair with synchronous tilt limiter, 4D armrests, and dynamic lumbar support.",
            Money.NonNegative(795.00m, "USD"),
            chairsCategoryId);

        var chGrade = chair.AddOptionGroup("Quality Grade", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 1);
        chGrade.AddOption("Grade 1 — Factory New", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        chGrade.AddOption("Grade 2 — Showroom Return", PriceAdjustmentType.FixedAmount, -95m, isDefault: false, displayOrder: 2);

        var chWarranty = chair.AddOptionGroup("Warranty", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 2);
        chWarranty.AddOption("5-Year Frame & Mesh Warranty", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        chWarranty.AddOption("12-Year Comprehensive Gold Plan", PriceAdjustmentType.FixedAmount, 90m, isDefault: false, displayOrder: 2);

        var chAddons = chair.AddOptionGroup("Ergonomic Accessories", OptionSelectionType.MultiSelect, isRequired: false, displayOrder: 3);
        chAddons.AddOption("Adjustable Mesh Headrest", PriceAdjustmentType.FixedAmount, 65m, isDefault: false, displayOrder: 1);
        chAddons.AddOption("Hardwood Quiet Casters", PriceAdjustmentType.FixedAmount, 35m, isDefault: false, displayOrder: 2);
        products.Add(chair);

        // 8. 4K Thunderbolt Dock (Computers & Tablets category)
        var dock = Product.Create(
            "Apex Thunderbolt 5 Studio Dock",
            "18-port aluminum desktop hub supporting dual 6K displays, 140W host charging, and 10GbE networking.",
            Money.NonNegative(329.00m, "USD"),
            computersCategoryId);

        var dkWarranty = dock.AddOptionGroup("Warranty", OptionSelectionType.SingleSelect, isRequired: true, displayOrder: 1);
        dkWarranty.AddOption("No Extended Warranty", PriceAdjustmentType.FixedAmount, 0m, isDefault: true, displayOrder: 1);
        dkWarranty.AddOption("24-Month Advance Replacement", PriceAdjustmentType.FixedAmount, 49m, isDefault: false, displayOrder: 2);

        var dkAddons = dock.AddOptionGroup("Cables & Mounting", OptionSelectionType.MultiSelect, isRequired: false, displayOrder: 2);
        dkAddons.AddOption("Braided 2m Thunderbolt Cable", PriceAdjustmentType.FixedAmount, 38m, isDefault: false, displayOrder: 1);
        dkAddons.AddOption("Under-Desk VESA Bracket", PriceAdjustmentType.FixedAmount, 24m, isDefault: false, displayOrder: 2);
        products.Add(dock);

        return products;
    }
}
