UPDATE Services SET Description = 'A flowing yoga class that links breath and movement.' WHERE Name = 'Vinyasa Yoga';
UPDATE Services SET Description = 'A high-energy group workout for all fitness levels.' WHERE Name = 'Group Fitness Class';
UPDATE Services SET Description = 'Targeted pressure for muscle tension and recovery.' WHERE Name = 'Deep Tissue Massage';
UPDATE Services SET Description = 'A relaxing full-body massage with long, flowing strokes.' WHERE Name = 'Swedish Massage';
UPDATE Services SET Description = 'One-on-one coaching built around your goals.' WHERE Name = 'Personal Training';

SELECT TOP 5 Kind, Channel, Status, RetryCount, LastError, CreatedAtUtc
FROM Messages
ORDER BY CreatedAtUtc DESC;


SELECT c.FirstName, c.LastName, c.BusinessId, b.DisplayName
FROM Clients c
JOIN Businesses b ON b.BusinessID = c.BusinessId;


