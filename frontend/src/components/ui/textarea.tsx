import * as React from "react"
import {
  composeRenderProps,
  TextArea as TextareaPrimitive,
} from "react-aria-components"

import { cn } from "@/lib/utils"

function Textarea({
  className,
  ...props
}: React.ComponentProps<typeof TextareaPrimitive>) {
  return (
    <TextareaPrimitive
      data-slot="textarea"
      className={composeRenderProps(className, (className) =>
        cn(
          "flex field-sizing-content min-h-16 w-full rounded border-2 border-border bg-background px-3 py-2 text-base text-foreground transition-all outline-none placeholder:text-muted-foreground focus-visible:ring-2 focus-visible:ring-ring focus-visible:shadow-[2px_2px_0px_0px_#2D2824] disabled:cursor-not-allowed disabled:bg-muted disabled:opacity-50 md:text-sm",
          className
        )
      )}
      {...props}
    />
  )
}

export { Textarea }
