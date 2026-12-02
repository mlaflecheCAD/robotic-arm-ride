
/* rideFoundation : concrete pedestal foundation block (civil, by others) - the fixed ground reference of RC-000.
 * ORIGIN mate connector = robot axis A1 at finished floor level (pedestal FLOOR and control system origin fasten here). */
annotation { "Feature Type Name" : "Ride Foundation", "Feature Type Description" : "Concrete pedestal foundation block (by others) with the ORIGIN mate connector at the robot axis / finished floor - the fixed reference of the ride assembly." }
export const rideFoundation = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Block size (square)" }
        isLength(definition.size_, { (meter) : [0.5, 1.68, 6] } as LengthBoundSpec);
        annotation { "Name" : "Block depth" }
        isLength(definition.depth, { (meter) : [0.2, 1.0, 4] } as LengthBoundSpec);
    }
    {
        const s = definition.size_ / 2;
        fCuboid(context, id + "blk", { "corner1" : vector(-s, -s, -definition.depth), "corner2" : vector(s, s, 0 * meter) });
        const q = qCreatedBy(id + "blk", EntityType.BODY);
        setProperty(context, { "entities" : q, "propertyType" : PropertyType.NAME, "value" : "RC-010 Pedestal foundation block, reinforced concrete (by others)" });
        setProperty(context, { "entities" : q, "propertyType" : PropertyType.MATERIAL, "value" : material("Concrete C30/37", 2400 * kilogram / meter ^ 3) });
        setProperty(context, { "entities" : q, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.72, 0.72, 0.70) });
        opMateConnector(context, id + "mc", { "coordSystem" : coordSystem(vector(0, 0, 0) * meter, vector(1, 0, 0), vector(0, 0, 1)), "owner" : q });
        setProperty(context, { "entities" : qCreatedBy(id + "mc", EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : "ORIGIN" });
    }, { "size_" : 1.68 * meter, "depth" : 1.0 * meter });
