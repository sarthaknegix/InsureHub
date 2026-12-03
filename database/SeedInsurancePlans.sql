
USE InsureHubDB;

INSERT INTO InsurancePlans
(
    PlanName,
    InsuranceType,
    Description,
    MinimumCoverage,
    MaximumCoverage,
    PremiumRate,
    IsActive,
    CreatedAt
)
SELECT
    v.PlanName,
    v.InsuranceType,
    v.Description,
    v.MinimumCoverage,
    v.MaximumCoverage,
    v.PremiumRate,
    1,
    SYSUTCDATETIME()
FROM
(
    VALUES
    (
        'Health Protect',
        'Health Insurance',
        'Medical and hospitalization coverage.',
        100000, 2500000, 2.00
    ),
    (
        'Life Secure',
        'Life Insurance',
        'Financial protection for families.',
        500000, 10000000, 1.50
    ),
    (
        'Motor Shield',
        'Motor Insurance',
        'Vehicle damage and accident protection.',
        50000, 5000000, 3.00
    ),
    (
        'Property Guard',
        'Property Insurance',
        'Residential property protection.',
        200000, 10000000, 1.00
    )
) AS v
(
    PlanName,
    InsuranceType,
    Description,
    MinimumCoverage,
    MaximumCoverage,
    PremiumRate
)
WHERE NOT EXISTS
(
    SELECT 1
    FROM InsurancePlans p
    WHERE p.PlanName = v.PlanName
);
